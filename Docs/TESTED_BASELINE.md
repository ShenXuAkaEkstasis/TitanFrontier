# Tested Baseline Policy

The 28 pre-existing C# scripts under `Assets/Scripts` are the locked v0.1 gameplay baseline.

The Release Ready package adds only editor/build/repository tooling around that baseline. It does not rebalance resources, technology, AI strategy, rocket costs, travel times, Europa, or Titan mechanics.

The original test history for this baseline:

- Unity Console: 0 red errors.
- Prototype sanity check: passed.
- Full game: reached an ending at approximately turn 180.

Use `python3 Tools/verify-tested-scripts.py` to verify that the original 28 scripts have not changed.
