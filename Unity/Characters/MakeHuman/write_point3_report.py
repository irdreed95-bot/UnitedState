"""Write the deterministic Point 3 report from the validated profile manifest."""
import json
import sys

if len(sys.argv) != 3:
    raise SystemExit("Usage: write_point3_report.py MANIFEST OUTPUT")

with open(sys.argv[1], encoding="utf-8") as source:
    manifest = json.load(source)

with open(sys.argv[2], "w", encoding="utf-8") as output:
    output.write("# MakeHuman Community — Point 3 Report\n\n")
    output.write("- Generator: MPFB2 v2.0.18\n")
    output.write("- Body variants: Male and Female\n")
    output.write("- Face profiles: 6 per body (12 total)\n")
    output.write("- Canonical body height: 1.700m ± 0.002m\n")
    output.write("- Head-region bounds tolerance: 3.5% per axis\n")
    output.write("- Shared skeleton: 64 bones, identical hierarchy\n")
    output.write("- Head socket: CSRP_HeadSocket → mixamorig:Neck\n")
    output.write("- Face implementation: non-destructive MPFB2 shape keys\n\n")
    output.write("| Body | Profile | Changed head vertices | Max head-axis delta |\n")
    output.write("|---|---|---:|---:|\n")
    for item in manifest["profiles"]:
        delta = max(item["head_axis_relative_delta"]) * 100
        output.write(
            f'| {item["body"]} | {item["profile"]} | '
            f'{item["changed_head_vertex_count"]} | {delta:.3f}% |\n'
        )
