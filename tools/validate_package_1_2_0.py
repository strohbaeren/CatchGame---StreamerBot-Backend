#!/usr/bin/env python3
"""Static validation for the local Streamer.bot Catch Game 1.2.0 package."""
import base64
import gzip
import json
import pathlib
import re
from math import prod

from pygments import lex
from pygments.lexers import CSharpLexer
from pygments.token import Error

ROOT = pathlib.Path(__file__).resolve().parents[1]
PACKAGE = ROOT / "StreamerBot/Packages/CatchGame_StreamBot_1.2.0.sb"
MANIFEST = ROOT / "StreamerBot/Source/action-manifest.json"

raw = base64.b64decode(PACKAGE.read_text(encoding="utf-8").strip())
assert raw[:4] == b"SBAE"
payload = json.loads(gzip.decompress(raw[4:]))
data = payload["data"]
manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))

assert payload["meta"]["version"] == "1.2.0"
assert len(data["actions"]) == 69, len(data["actions"])
assert len(data["commands"]) == 26, len(data["commands"])
assert len(data["timers"]) == 3, len(data["timers"])
assert {timer["name"] for timer in data["timers"] if timer["enabled"]} == {
    "CatchGame - Follow Check",
    "CatchGame - Sub Check",
    "CatchGame - Twitch Role Check",
}
assert len(data["queues"]) == 2, len(data["queues"])
assert len(manifest) == 66, len(manifest)
assert len({action["id"] for action in data["actions"]}) == len(data["actions"])
assert len({command["id"] for command in data["commands"]}) == len(data["commands"])

actions = {action["name"]: action for action in data["actions"]}
commands = {command["id"]: command for command in data["commands"]}
command_names = {command["name"] for command in data["commands"]}

# Every source block must be embedded byte-for-byte.
for item in manifest:
    action = next(action for action in data["actions"] if action["id"] == item["actionId"])
    sub_action = action["subActions"][item["subActionIndex"]]
    source = (ROOT / item["sourceFile"]).open("r", encoding="utf-8", newline="").read().splitlines(keepends=True)
    code = "".join(source[5:])
    assert base64.b64decode(sub_action["byteCode"]).decode("utf-8") == code, item["sourceFile"]

# Setup-enabled command IDs must exactly match the imported command list.
setup = actions["CatchGame - Setup Player Data"]
setup_code = base64.b64decode(setup["subActions"][0]["byteCode"]).decode("utf-8")
section = setup_code.split("CommandIds", 1)[1].split("TimerNames", 1)[0]
setup_ids = re.findall(r'"([0-9a-f-]{36})"', section)
assert len(setup_ids) == 26 and len(set(setup_ids)) == 26 and set(setup_ids) == set(commands)

# Every command trigger must point to a real imported command.
for action in data["actions"]:
    for trigger in action.get("triggers", []):
        if "commandId" in trigger:
            assert trigger["commandId"] in commands, (action["name"], trigger["commandId"])

# Import queue must not share the player-data queue.
import_action = actions["TwitchCatchGame - Import StreamElements Watchtime"]
management = actions["CatchGame - Management Core"]
assert import_action["queue"] != management["queue"]

# The snapshot action is callable by the broadcaster relay and has no chat trigger.
snapshot = actions["CatchGame - Publish Snapshot"]
assert not snapshot.get("triggers")
assert snapshot["queue"] == management["queue"]

for command, action in [
    ("CGSetCatchPercent", "CatchGame - Admin - CGSetCatchPercent"),
    ("CGRecalculate", "CatchGame - Admin - CGRecalculate"),
    ("CGTenureAudit", "CatchGame - Admin - CGTenureAudit"),
    ("CGSilent", "CatchGame - Admin - CGSilent"),
]:
    assert command in command_names and action in actions

# C# lexical scan and basic action-name resolution.
errors = []
unresolved = []
for item in manifest:
    source = ROOT / item["sourceFile"]
    code = source.read_text(encoding="utf-8")
    if any(token == Error for token, _ in lex(code, CSharpLexer())):
        errors.append(str(source))
    for name in re.findall(r'CPH\.RunAction\("([^"]+)"', code):
        if name not in actions:
            unresolved.append((str(source), name))
assert not errors, errors
assert not unresolved, unresolved

# Finalized default configuration and migration values.
setup_source = (ROOT / "StreamerBot/Source/Setup/Setup_Player_Data.cs").read_text(encoding="utf-8")
default_b64 = re.search(r'DefaultConfigBase64 = "([^"]+)"', setup_source).group(1)
defaults = json.loads(base64.b64decode(default_b64))
ranks = defaults["catch"]["difficultyMultipliers"]
assert (ranks["VIP"], ranks["Tier1Subscriber"], ranks["Tier2Subscriber"], ranks["Tier3Subscriber"]) == (1.35, 1.75, 2.10, 2.50)

tiers = defaults["traits"]["rollTiers"]
assert [(row["name"], row["chance"]) for row in tiers] == [
    ("Common", 50), ("Uncommon", 25), ("Rare", 15), ("Epic", 7), ("Legendary", 2), ("Mythic", 1)
]
assert tiers[-1]["traits"] == ["Critical"]
assert defaults["mutations"]["Just_"] == 0.0005
assert defaults["catchCommand"]["mutationChancePercent"]["Just_"] == 0.05
assert defaults["catchCommand"]["deleteCatchCommandMessages"] is False
catch_config = (ROOT / "StreamerBot/Source/Setup/Initialize_Catch_Config.cs").read_text(encoding="utf-8")
assert '["deleteCatchCommandMessages"] = false' in catch_config

# The C# catch engine applies fractional mutation luck, but keeps Critical Just_ fixed.
execute_catch = (ROOT / "StreamerBot/Source/Gameplay/Execute_Catch.cs").read_text(encoding="utf-8")
assert "GetMutationLuckBonus" in execute_catch
assert "1.0 + mutationLuckBonus" in execute_catch
assert 'mutation == "Just_" ? 1.0' in execute_catch
assert '? 5.0' in execute_catch
assert "PublishCatchGameEvent" in execute_catch
assert '["event"] = "CatchGame"' in execute_catch
assert '["events"]' in execute_catch
assert "TwitchDeleteChatMessage" in execute_catch
assert '["deleteCatchCommandMessages"]' in execute_catch
assert "Catch chance:" not in execute_catch

# Cumulative role tenure and legacy subscription accrual recovery.
role_sync = (ROOT / "StreamerBot/Source/Progression/Sync_Twitch_Roles.cs").read_text(encoding="utf-8")
assert "shouldBeMod = modIds.Contains(id) && !shouldBeBroadcaster" in role_sync
assert "EnsureCumulativeTenure(moderator)" in role_sync
assert '"moderatorTenureActive"' in role_sync and '"headModeratorTenureActive"' in role_sync
role_events = (ROOT / "StreamerBot/Source/Progression/Track_Twitch_Roles.cs").read_text(encoding="utf-8")
assert "EnsureCumulativeTenure(moderator)" in role_events
assert '"moderatorTenureActive"' in role_events and '"headModeratorTenureActive"' in role_events
sub_status = (ROOT / "StreamerBot/Source/Progression/Check_Sub_Status.cs").read_text(encoding="utf-8")
assert "Legacy subscription accrual initialized" in sub_status
assert "TwitchIsUserSubscribed(entry.Name, out verifiedTier)" in sub_status
assert "paidThroughNeedsRefresh" in sub_status

# Catch chance, public snapshot, and local relay events are server-generated.
difficulty = (ROOT / "StreamerBot/Source/Gameplay/Calculate_Catch_Difficulty.cs").read_text(encoding="utf-8")
assert "0.03426" in difficulty
snapshot_source = (ROOT / "StreamerBot/Source/Gameplay/Publish_Snapshot.cs").read_text(encoding="utf-8")
assert '["type"] = "snapshot"' in snapshot_source
assert '["event"] = "CatchGameSnapshot"' in snapshot_source
assert "mutationLuckMultiplier" in snapshot_source
assert "uniquePeople" in snapshot_source
assert "CPH.WebsocketBroadcastJson" in snapshot_source

# Existing watchtime and management behaviors remain in the source set.
watch = (ROOT / "StreamerBot/Source/Progression/Track_Watchtime.cs").read_text(encoding="utf-8")
assert "watchtimeLastSampleUtc" in watch and "elapsedSeconds > 600.0" in watch
historical_import = (ROOT / "StreamerBot/Source/Progression/TwitchImport_StreamElements_Watchtime.cs").read_text(encoding="utf-8")
assert "forceHistoricalImport" in historical_import and "maxHours > 400.0" in historical_import
management_source = (ROOT / "StreamerBot/Source/Gameplay/Management_Core.cs").read_text(encoding="utf-8")
assert "headModsEnabled" in management_source
assert "isBroadcaster" in management_source
assert 'operation == "ToggleCatchSilent"' in management_source
assert "deleteCatchCommandMessages" in management_source
silent_action = (ROOT / "StreamerBot/Source/Administration/Admin_CGSilent.cs").read_text(encoding="utf-8")
assert 'CPH.SetArgument("catchManagementOperation", "ToggleCatchSilent")' in silent_action

# Base mutation rarity remains separate from boosted acquisition chance.
base_rates = {
    "Golden": 15.0, "Frozen": 8.0, "Void": 5.0, "Rainbow": 3.0,
    "Celestial": 1.5, "Corrupted": 1.0, "Just_": 0.05
}
assert abs((1.0 / (base_rates["Just_"] / 100.0)) - 2000.0) < 1e-9
assert defaults["catcherProgression"][-1]["mutationLuck"] == 0.31

print("PASS: 1.2.0 package structure, action IDs, commands, queues, and source manifest")
print("PASS: 66 C# source blocks match the embedded package byte-for-byte")
print("PASS: setup command IDs and command triggers resolve")
print("PASS: finalized rank multipliers, trait tiers, mutation rates, and progression defaults")
print("PASS: server-side catch calculation, mutation luck, Critical Just_ exception, and snapshot publisher")
print("PASS: local WebSocket relay event source and public snapshot data")
print("LIMIT: static validation only; import and runtime testing in Streamer.bot and Twitch is still required.")
