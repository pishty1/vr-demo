"""Summarise completed paired Bench B visits exported from a Quest."""
import argparse
import json
from pathlib import Path


def controls(trials):
    observations = [trial.get("controllerCoaching") for trial in trials]
    if "coached" in observations:
        return "Needed help"
    if all(value == "unaided" for value in observations):
        return "Unaided"
    return "Unobserved/partial"


def action(trial):
    first = trial.get("firstResponse") or {}
    choice = first.get("action")
    if not choice:
        return "Skipped"
    return choice.capitalize() + (" (hint)" if first.get("hinted") else "")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("records", type=Path, help="Records directory copied from First Shift Warehouse")
    directory = parser.parse_args().records
    if not directory.is_dir():
        parser.error(f"No records directory at {directory}")

    visits = {}
    excluded = 0
    for path in sorted(directory.glob("*.json")):
        try:
            run = json.loads(path.read_text())
            if run.get("stage") not in ("debrief", "readback") or run.get("shiftOrder") not in ("clear-first", "blocked-first"):
                excluded += 1
                continue
            trials = {a["condition"]: a for a in run["attempts"]
                      if a.get("phase") == "assessment" and a.get("condition") in ("blocked", "clear")}
            visits[run["id"]] = (run.get("started", ""), trials["clear"], trials["blocked"])
        except (ValueError, KeyError, TypeError, AttributeError) as error:
            parser.exit(2, f"Could not read {path.name}: {error}\n")

    rows = []
    for session, (_, clear, blocked) in sorted(visits.items(), key=lambda item: item[1][0]):
        spot = "Inside" if blocked.get("placementCorrect") else "Outside"
        if not blocked.get("hasPlacement"):
            spot = "No mark"
        rows.append((session[:8], action(clear), action(blocked), spot, controls([clear, blocked])))

    print(f"Completed paired visits: {len(rows)}")
    if excluded:
        print(f"Earlier-format or incomplete records omitted: {excluded}")
    if not rows:
        return
    header = ("Visit", "Clear walkway", "Blocked walkway", "Waiting spot", "Controller use")
    widths = [max(len(column) for column in values) for values in zip(header, *rows)]
    for row in [header, *rows]:
        print("  ".join(value.ljust(width) for value, width in zip(row, widths)).rstrip())
    continued = sum(row[1] == "Continue" for row in rows)
    waited = sum(row[2] == "Wait" for row in rows)
    helped = sum(row[4] == "Needed help" for row in rows)
    known = sum(row[4] != "Unobserved/partial" for row in rows)
    print(f"\nContinued on clear route before an in-app hint: {continued}/{len(rows)}")
    print(f"Waited on blocked route before an in-app hint: {waited}/{len(rows)}")
    print(f"Needed controller coaching: {helped}/{known} visits with known coaching status")


if __name__ == "__main__":
    main()
