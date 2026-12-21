#!/usr/bin/env python3
"""Extract embedded C# from a Streamer.bot .sb export into readable files."""
import argparse, base64, gzip, json, pathlib, re, shutil

def slug(value):
    value = value.replace("CatchGame - ", "")
    return re.sub(r"[^A-Za-z0-9]+", "_", value).strip("_")

def category(name):
    n = name.lower()
    if any(k in n for k in ["setup", "config"]): return "Setup"
    if any(k in n for k in ["trait", "mutation"]): return "Traits"
    if any(k in n for k in ["follow", "sub", "mod", "role", "badge", "watchtime", "tenure"]): return "Progression"
    if any(k in n for k in ["admin", "clear", "grant", "remove", "set", "import", "head moderator"]): return "Administration"
    if any(k in n for k in ["catch", "collection", "top catcher", "stats", "rarity"]): return "Gameplay"
    if any(k in n for k in ["player", "register"]): return "PlayerData"
    return "Testing"

def decode_export(path):
    encoded = path.read_text(encoding="utf-8").strip()
    raw = base64.b64decode(encoded)
    if raw[:4] != b"SBAE": raise ValueError("Not a Streamer.bot SBAE export.")
    return json.loads(gzip.decompress(raw[4:]))

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("export", type=pathlib.Path)
    ap.add_argument("output", type=pathlib.Path)
    args = ap.parse_args()
    payload = decode_export(args.export)
    args.output.mkdir(parents=True, exist_ok=True)
    entries = []
    for action in payload["data"]["actions"]:
        for index, sub in enumerate(action.get("subActions", [])):
            if sub.get("type") != 99999 or not sub.get("byteCode"): continue
            code = base64.b64decode(sub["byteCode"]).decode("utf-8-sig")
            cat = category(action["name"])
            filename = slug(action["name"]) + (f"_{index+1}" if index else "") + ".cs"
            target = args.output / "Source" / cat / filename
            target.parent.mkdir(parents=True, exist_ok=True)
            header = (
                f"// Extracted from Streamer.bot action: {action['name']}\n"
                f"// Action ID: {action['id']}\n"
                f"// Sub-action index: {index}\n"
                "// Keep this file as one Streamer.bot CPHInline script.\n\n"
            )
            target.write_text(header + code, encoding="utf-8")
            entries.append({
                "actionName": action["name"], "actionId": action["id"],
                "sourceFile": target.relative_to(args.output).as_posix(),
                "subActionIndex": index, "references": sub.get("references", []),
                "precompile": sub.get("precompile", False), "queue": action.get("queue")
            })
    (args.output/"Source"/"action-manifest.json").write_text(json.dumps(entries, indent=2), encoding="utf-8")
    print(f"Extracted {len(entries)} C# blocks from {len(payload['data']['actions'])} actions.")

if __name__ == "__main__": main()
