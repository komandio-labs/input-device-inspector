# Custom device profiles

The profile editor writes version 1 JSON files to `%LOCALAPPDATA%/DeviceInspector/profiles`. The **Profiles** folder button opens this directory. Each profile identifies the input provider and device, records named physical controls and their observed mappings, and stores the coverage method and guided-tour completion state.

Button, axis, and POV mappings refer to the selected provider's input names. A mapped profile drives the app's physical-control view and button matrix; generic API button slots are only shown when no profile matches. A profile can remain incomplete, with its missing coverage called out in the app and exported report.

Custom profiles may include an optional `axisInversions` object. Its keys are normalized axis tokens such as `x`, `y`, `rz`, or `slider1`; values are booleans recording the user's **Invert** choice. Missing keys mean `false`. The inspector updates this object when an Invert checkbox changes, so custom profiles restore the axis display orientation on later runs. Older version 1 profiles without this property remain valid. Built-in bundled profiles are read-only and do not save local inversion preferences.

Use **Export support** to produce a `.kprofile` package. Review its included identifiers and diagnostic report before sharing. Profile import into Kontrol and merging a reviewed profile into the bundled catalog are separate workflows.
