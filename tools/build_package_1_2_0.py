#!/usr/bin/env python3
"""Build the local Streamer.bot Catch Game 1.2.0 package."""
import argparse
import base64
import gzip
import json
import pathlib
import uuid


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--baseline",
        type=pathlib.Path,
        default=pathlib.Path("StreamerBot/Packages/TwitchCatchGame_Self_Installing_1.1.5.sb"),
    )
    parser.add_argument(
        "--output",
        type=pathlib.Path,
        default=pathlib.Path("StreamerBot/Packages/CatchGame_StreamBot_1.2.0.sb"),
    )
    args = parser.parse_args()

    root = pathlib.Path(__file__).resolve().parents[1]
    manifest_path = root / "StreamerBot/Source/action-manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))

    encoded = args.baseline.read_text(encoding="utf-8").strip()
    raw = base64.b64decode(encoded)
    if raw[:4] != b"SBAE":
        raise ValueError("Baseline is not a Streamer.bot SBAE export.")
    payload = json.loads(gzip.decompress(raw[4:]))
    data = payload["data"]

    # Background tracking must start immediately after import. Setup also
    # enables these timers, but the exported package should not depend on
    # the broadcaster running Setup again.
    required_timers = {
        "CatchGame - Follow Check",
        "CatchGame - Sub Check",
        "CatchGame - Twitch Role Check",
    }
    found_timers = set()
    for timer in data.get("timers", []):
        if timer.get("name") in required_timers:
            timer["enabled"] = True
            found_timers.add(timer["name"])
    if found_timers != required_timers:
        raise ValueError("Missing required background timers: " + str(sorted(required_timers - found_timers)))

    payload["meta"]["version"] = "1.2.0"
    payload["meta"]["description"] = (
        "Twitch Catch Game 1.2.0: local Streamer.bot-authoritative calculations and player data, "
        "read-only Twitch Extension viewer display, and broadcaster-only local WebSocket/PubSub relay."
    )

    by_name = {action["name"]: action for action in data["actions"]}

    # Keep historical import work in its own queue so management recalculation
    # can safely await it without blocking the player-data queue.
    import_action = by_name["TwitchCatchGame - Import StreamElements Watchtime"]
    import_queue = "a95a8c50-8c4e-4b1b-a1a9-1cfc58c39b3d"
    import_action["queue"] = import_queue
    if not any(queue["id"] == import_queue for queue in data.get("queues", [])):
        data.setdefault("queues", []).append({
            "id": import_queue,
            "blocking": True,
            "name": "CatchGame - Historical Import"
        })
    for item in manifest:
        if item["actionName"] == import_action["name"]:
            item["queue"] = import_queue

    template_action = by_name["CatchGame - Admin - CGSetModTime"]
    template_command = next(command for command in data["commands"] if command["name"] == "CGSetModTime")

    # Add the three management actions/commands introduced in 1.1.8.
    command_items = [item for item in manifest if item.get("commandId")]
    for item in command_items:
        if item["actionName"] in by_name:
            raise ValueError("New action already exists: " + item["actionName"])
        action = json.loads(json.dumps(template_action))
        action["id"] = item["actionId"]
        action["name"] = item["actionName"]
        action["queue"] = item.get("queue") or template_action.get("queue")
        action["triggers"] = [{
            "commandId": item["commandId"],
            "id": item["triggerId"],
            "type": 401,
            "enabled": True,
            "exclusions": []
        }]
        action["subActions"][0]["id"] = str(uuid.uuid4())
        action["subActions"][0]["parentId"] = item["actionId"]
        data["actions"].append(action)

        command = json.loads(json.dumps(template_command))
        command["id"] = item["commandId"]
        command["name"] = item["commandName"]
        command["command"] = item["commandText"]
        command["_uiIwwMNAAL8h4D3YWTFGiJcGDYdb"] = item["commandText"]
        command["enabled"] = False
        command["group"] = "CatchGame - Management"
        data["commands"].append(command)
        by_name[item["actionName"]] = action

    # Add the broadcaster-requested snapshot action. It has no chat command;
    # the broadcaster live relay invokes it over the local WebSocket connection.
    snapshot_item = next(item for item in manifest if item["actionName"] == "CatchGame - Publish Snapshot")
    if snapshot_item["actionName"] in by_name:
        raise ValueError("Snapshot action already exists.")
    snapshot_action = json.loads(json.dumps(template_action))
    snapshot_action["id"] = snapshot_item["actionId"]
    snapshot_action["name"] = snapshot_item["actionName"]
    snapshot_action["queue"] = snapshot_item.get("queue") or template_action.get("queue")
    snapshot_action["triggers"] = []
    snapshot_action["subActions"][0]["id"] = str(uuid.uuid4())
    snapshot_action["subActions"][0]["parentId"] = snapshot_item["actionId"]
    data["actions"].append(snapshot_action)
    by_name[snapshot_item["actionName"]] = snapshot_action

    # Re-embed every readable C# source block from the manifest.
    lookup = {(item["actionId"], item["subActionIndex"]): item for item in manifest}
    updated = set()
    for action in data["actions"]:
        for index, sub_action in enumerate(action.get("subActions", [])):
            key = (action["id"], index)
            if key not in lookup:
                continue
            item = lookup[key]
            if item["actionName"] != action["name"]:
                raise ValueError("Action name mismatch for " + action["id"])
            source_path = root / item["sourceFile"]
            lines = source_path.open("r", encoding="utf-8", newline="").read().splitlines(keepends=True)
            if len(lines) < 5 or not lines[0].startswith("// Extracted from Streamer.bot"):
                raise ValueError("Invalid extraction header: " + str(source_path))
            code = "".join(lines[5:])
            sub_action["byteCode"] = base64.b64encode(code.encode("utf-8")).decode("ascii")
            updated.add(key)

    if len(updated) != len(manifest):
        missing = [
            item for item in manifest
            if (item["actionId"], item["subActionIndex"]) not in updated
        ]
        raise ValueError("Not all source files were embedded: " + str(missing[:4]))

    action_ids = [action["id"] for action in data["actions"]]
    command_ids = [command["id"] for command in data["commands"]]
    if len(action_ids) != len(set(action_ids)):
        raise ValueError("Duplicate action IDs.")
    if len(command_ids) != len(set(command_ids)):
        raise ValueError("Duplicate command IDs.")

    package = b"SBAE" + gzip.compress(
        json.dumps(payload, separators=(",", ":"), ensure_ascii=False).encode("utf-8"),
        compresslevel=9,
        mtime=0,
    )
    output = root / args.output
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(base64.b64encode(package).decode("ascii"), encoding="utf-8")

    print("Built", output)
    print("Actions:", len(data["actions"]))
    print("Commands:", len(data["commands"]))
    print("Timers:", len(data["timers"]))
    print("Queues:", len(data["queues"]))
    print("C# blocks:", len(updated))


if __name__ == "__main__":
    main()
