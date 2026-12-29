# SLIPI CONTROL v13 — Ultimate UI pass

## Navigation
- Consolidated the primary navigation into six destinations: Home, Games, Crosshair, Clips, Monitoring and Settings.
- Existing optimization, cleanup, personalization, history, and general settings pages are grouped under Settings instead of occupying primary navigation slots.
- Existing crosshair, games and capture pages are retained rather than recreated.
- The capture page remains the shared place for replay clips, manual recordings and screenshots.

## Visual system
- Refined the dark graphite surfaces and violet accent palette.
- Increased card padding and corner radius, improved border contrast and text contrast.
- Added consistent dark input and combo-box styling.
- Increased the default window size while preserving a smaller minimum size.

## Localization
- Added navigation strings for Home, Monitoring and Clips to the English dictionary so these labels follow the selected language.
- The language system remains centralized in `lang/en.json` and `Tr`.

## Verification
- XAML and project XML parse successfully.
- English localization JSON parses successfully.
- A .NET build was not run in this environment because the .NET SDK is unavailable. Runtime behavior and Windows-specific capture/overlay functionality still require verification on Windows.

## Capture reliability carried forward
- Replay length is validated to 15–300 seconds.
- Replay export computes its start offset from the measured joined-buffer duration and seeks accurately before re-encoding.
- The shared gallery defaults to the four newest items and provides a switch to the full library.
