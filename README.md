# ToneWin

ToneWin is a lightweight Windows Forms app for building and playing one or more QCII-style two-tone sequences.

## Current behavior

- Plays one or more A/B tone pairs in sequence.
- Uses a simple grid with drop-down selectors for tone A and tone B.
- Switches between FDMA and TDMA-compatible tone sets with a checkbox.
- Applies shared global timing values for tone A, tone B, the A-B gap, and the gap between pairs.
- Ships with the bundled `tone_catalog.json` used by the macOS `ToneOut` app.
- Loads that catalog automatically at startup, so there is nothing to import or swap in the app.

## Tone catalog format

ToneWin expects the same JSON structure as the existing macOS app:

```json
{
  "fdma": [
    { "id": "fdma_001", "label": "283 Hz", "frequency": 283.0 }
  ],
  "tdma": [
    { "id": "tdma_001", "label": "281.25 Hz", "frequency": 281.25 }
  ]
}
```

## Build

```bash
dotnet build Windows/ToneWin.Windows/ToneWin.Windows.csproj
```
