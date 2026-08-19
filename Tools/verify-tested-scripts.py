#!/usr/bin/env python3
from pathlib import Path
import hashlib, json, sys
root = Path(__file__).resolve().parents[1]
expected = json.loads((root / "Docs" / "TESTED_SCRIPT_HASHES.json").read_text(encoding="utf-8"))
failed = []
for rel, digest in expected.items():
    p = root / rel
    actual = hashlib.sha256(p.read_bytes()).hexdigest() if p.exists() else "MISSING"
    if actual != digest:
        failed.append((rel, digest, actual))
if failed:
    print("FAIL: tested gameplay baseline changed")
    for rel, exp, got in failed:
        print(f"  {rel}\n    expected {exp}\n    got      {got}")
    sys.exit(1)
print(f"PASS: {len(expected)} tested baseline scripts are unchanged.")
