# Bundled device references

Generated from the offline snapshots bundled with Input Device Inspector. Snapshot date: **2026-11-30**. Refresh this file after updating the data by running `pwsh -NoProfile -File scripts/Update-SupportedDevices.ps1` from the repository root. Do not edit the generated tables by hand.

These lists describe database records, not a guarantee that every hardware revision or firmware configuration will match. The app uses device IDs and reported names when choosing a physical reference.

## Joystick Gobloon catalog records

**64 catalog records; 4 currently load as built-in control profiles.** Other records are reference-only and the app falls back to live inventory because they have no control callouts. A matching built-in profile may require a reported name as well as the vendor ID; a product ID is included only where the source catalog provides one.

Source snapshot commit: `cb1a9059d5387257d1fe6e29b6122d8080e6134a`.

| Brand | Model | Match hints from catalog | Inspector status |
| --- | --- | --- | --- |
| Honeycomb | Alpha Flight Controls | VID 0x294B; Alpha Flight Controls | Reference only; live inventory fallback |
| Honeycomb | Alpha Flight Controls Lite | VID 0x294B; Alpha Flight Controls Lite<br>VID 0x294B; Alpha Lite | Reference only; live inventory fallback |
| Honeycomb | Alpha Flight Controls XPC | VID 0x294B; Alpha Flight Controls XPC<br>VID 0x294B; Alpha XPC | Reference only; live inventory fallback |
| Honeycomb | Bravo Throttle Quadrant | VID 0x294B; Bravo Throttle | Reference only; live inventory fallback |
| Honeycomb | Bravo Throttle Quadrant Lite | VID 0x294B; Bravo Throttle Quadrant Lite<br>VID 0x294B; Bravo Lite | Reference only; live inventory fallback |
| Honeycomb | Charlie Rudder Pedals | VID 0x294B; Charlie | Reference only; live inventory fallback |
| Honeycomb | Echo Aviation Controller | VID 0x294B; Echo | Reference only; live inventory fallback |
| Honeycomb | Echo Aviation Controller XPC | VID 0x294B; Echo Aviation Controller XPC<br>VID 0x294B; Echo XPC | Reference only; live inventory fallback |
| Honeycomb | Foxtrot Aviation Stick | VID 0x294B; Foxtrot | Reference only; live inventory fallback |
| Honeycomb | Sierra TPM Module | VID 0x294B; Sierra | Reference only; live inventory fallback |
| Logitech | Extreme 3D Pro | VID 0x046D / PID 0xC215<br>VID 0x06A3; Extreme 3D<br>VID 0x046D; Extreme 3D<br>VID 0x0738; Extreme 3D | Reference only; live inventory fallback |
| Logitech | Flight Multi Panel | VID 0x06A3 / PID 0x0D06<br>VID 0x06A3; Multi Panel<br>VID 0x046D; Multi Panel<br>VID 0x0738; Multi Panel | Reference only; live inventory fallback |
| Logitech | Flight Radio Panel | VID 0x06A3 / PID 0x0D05<br>VID 0x06A3; Radio Panel<br>VID 0x046D; Radio Panel<br>VID 0x0738; Radio Panel | Reference only; live inventory fallback |
| Logitech | Flight Rudder Pedals | VID 0x06A3 / PID 0x0763<br>VID 0x06A3; Flight Rudder Pedals<br>VID 0x046D; Flight Rudder Pedals<br>VID 0x0738; Flight Rudder Pedals | Reference only; live inventory fallback |
| Logitech | Flight Switch Panel | VID 0x06A3 / PID 0x0D67<br>VID 0x06A3; Switch Panel<br>VID 0x046D; Switch Panel<br>VID 0x0738; Switch Panel | Reference only; live inventory fallback |
| Logitech | Flight Throttle Quadrant | VID 0x06A3 / PID 0x0C2D<br>VID 0x06A3; Throttle Quadrant<br>VID 0x046D; Throttle Quadrant<br>VID 0x0738; Throttle Quadrant | Reference only; live inventory fallback |
| Logitech | Flight Yoke System | VID 0x06A3 / PID 0x0BAC<br>VID 0x06A3; Flight Yoke<br>VID 0x046D; Flight Yoke<br>VID 0x0738; Flight Yoke | Reference only; live inventory fallback |
| Logitech | X52 H.O.T.A.S. | VID 0x06A3 / PID 0x075C<br>VID 0x06A3 / PID 0x0255<br>VID 0x06A3; X52 H.O.T.A.S.<br>VID 0x046D; X52 H.O.T.A.S.<br>VID 0x0738; X52 H.O.T.A.S.<br>VID 0x06A3; X52 Flight Control<br>VID 0x046D; X52 Flight Control<br>VID 0x0738; X52 Flight Control | Reference only; live inventory fallback |
| Logitech | X52 Professional H.O.T.A.S. | VID 0x06A3 / PID 0x0762<br>VID 0x06A3; X52 Professional<br>VID 0x046D; X52 Professional<br>VID 0x0738; X52 Professional<br>VID 0x06A3; X52 Pro<br>VID 0x046D; X52 Pro<br>VID 0x0738; X52 Pro | Reference only; live inventory fallback |
| Logitech | X56 Stick | VID 0x0738 / PID 0x2221<br>VID 0x06A3; X56 H.O.T.A.S. Stick<br>VID 0x046D; X56 H.O.T.A.S. Stick<br>VID 0x0738; X56 H.O.T.A.S. Stick<br>VID 0x06A3; X-56 Rhino Stick<br>VID 0x046D; X-56 Rhino Stick<br>VID 0x0738; X-56 Rhino Stick<br>VID 0x06A3; X56 Stick<br>VID 0x046D; X56 Stick<br>VID 0x0738; X56 Stick | Reference only; live inventory fallback |
| Logitech | X56 Throttle | VID 0x0738 / PID 0xA221<br>VID 0x06A3; X56 H.O.T.A.S. Throttle<br>VID 0x046D; X56 H.O.T.A.S. Throttle<br>VID 0x0738; X56 H.O.T.A.S. Throttle<br>VID 0x06A3; X-56 Rhino Throttle<br>VID 0x046D; X-56 Rhino Throttle<br>VID 0x0738; X-56 Rhino Throttle<br>VID 0x06A3; X56 Throttle<br>VID 0x046D; X56 Throttle<br>VID 0x0738; X56 Throttle | Reference only; live inventory fallback |
| MOZA | AB6 Flight Simulator | VID 0x346E; AB6 | Reference only; live inventory fallback |
| MOZA | AY210 Yoke | VID 0x346E; AY210 | Reference only; live inventory fallback |
| MOZA | AY90 Yoke | VID 0x346E; AY90 | Reference only; live inventory fallback |
| MOZA | FMP18 Panel | VID 0x346E; FMP18 | Reference only; live inventory fallback |
| MOZA | MGX1000 Instrument Panel | VID 0x346E; MGX1000 | Reference only; live inventory fallback |
| MOZA | MRP Rudder Pedals | VID 0x346E; MRP | Reference only; live inventory fallback |
| MOZA | MTP Throttle | VID 0x346E; MTP | Reference only; live inventory fallback |
| MOZA | MTQ Throttle Quadrant | VID 0x346E; MTQ | Reference only; live inventory fallback |
| VIRPIL | CDT-AEROMAX (left) | VID 0x3344; L-VPC Stick CDT-AEROMAX<br>VID 0x3344; CDT-AEROMAX L | Reference only; live inventory fallback |
| VIRPIL | CDT-AEROMAX (right) | VID 0x3344; CDT-AEROMAX<br>VID 0x3344; R-VPC Stick CDT-AEROMAX | Reference only; live inventory fallback |
| VIRPIL | CDT-VMAX Throttle | VID 0x3344; VMAX | Reference only; live inventory fallback |
| VIRPIL | Control Panel #1 | VID 0x3344; Panel #1 | Reference only; live inventory fallback |
| VIRPIL | Control Panel #2 | VID 0x3344; Panel #2 | Reference only; live inventory fallback |
| VIRPIL | Control Panel #3 | VID 0x3344; Panel #3 | Reference only; live inventory fallback |
| VIRPIL | MongoosT-50CM4 Throttle | VID 0x3344; 50CM4 | Reference only; live inventory fallback |
| VIRPIL | R1-FALCON Rudder Pedals | VID 0x3344; FALCON | Reference only; live inventory fallback |
| VIRPIL | R1-LEGEND Rudder Pedals | VID 0x3344; LEGEND | Reference only; live inventory fallback |
| VIRPIL | VMAX Prime Throttle | VID 0x3344; VMAX Prime | Reference only; live inventory fallback |
| VKB | Gladiator NXT EVO F-14 | VID 0x231D; Gladiator EVO F14 | Reference only; live inventory fallback |
| VKB | Gladiator NXT EVO WWII (KG12) | VID 0x231D; Gladiator EVO KG12<br>VID 0x231D; Gladiator EVO WWII | Reference only; live inventory fallback |
| VKB | Gladiator NXT EVO (left) | VID 0x231D; Gladiator EVO L | Built-in profile (20 callouts) |
| VKB | Gladiator NXT EVO Omni Throttle (left) | VID 0x231D; Gladiator EVO OT L | Built-in profile (20 callouts) |
| VKB | Gladiator NXT EVO Omni Throttle (right) | VID 0x231D; Gladiator EVO OT R | Built-in profile (20 callouts) |
| VKB | Gladiator NXT EVO (right) | VID 0x231D; Gladiator EVO R | Built-in profile (20 callouts) |
| VKB | Gunfighter Mk.IV F-14 | VID 0x231D; Gunfighter F14<br>VID 0x231D; Gunfighter F-14 | Reference only; live inventory fallback |
| VKB | Gunfighter Mk.IV WWII (KG12) | VID 0x231D; Gunfighter KG12<br>VID 0x231D; Gunfighter WWII | Reference only; live inventory fallback |
| VKB | Gunfighter Mk.IV MCG Pro | VID 0x231D; Modern Combat Pro<br>VID 0x231D; MCG Pro | Reference only; live inventory fallback |
| VKB | Gunfighter Mk.IV MCG Ultimate | VID 0x231D; Modern Combat Ultimate<br>VID 0x231D; MCG Ultimate | Reference only; live inventory fallback |
| VKB | Gunfighter Mk.IV SCG (left) | VID 0x231D; Space Gunfighter L | Reference only; live inventory fallback |
| VKB | Gunfighter Mk.IV SCG (right) | VID 0x231D; Space Gunfighter | Reference only; live inventory fallback |
| VKB | STECS Modern Throttle Max | VID 0x231D; Modern Throttle Max | Reference only; live inventory fallback |
| VKB | STECS Modern Throttle Mini | VID 0x231D; Modern Throttle Mini | Reference only; live inventory fallback |
| VKB | STECS Modern Throttle Mini Plus | VID 0x231D; Modern Throttle Mini Plus | Reference only; live inventory fallback |
| VKB | STECS Modern Throttle Standard | VID 0x231D; Modern Throttle Standard | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Max (left) | VID 0x231D; Space-L Throttle Max | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Max (right) | VID 0x231D; Space-R Throttle Max | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Mini (left) | VID 0x231D; Space-L Throttle Mini | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Mini Plus (left) | VID 0x231D; Space-L Throttle Mini Plus | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Mini Plus (right) | VID 0x231D; Space-R Throttle Mini Plus | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Mini (right) | VID 0x231D; Space-R Throttle Mini | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Standard (left) | VID 0x231D; Space-L Throttle Standard | Reference only; live inventory fallback |
| VKB | STECS Space Throttle Standard (right) | VID 0x231D; Space-R Throttle Standard | Reference only; live inventory fallback |
| VKB | T-Rudder Mk.V | VID 0x231D; T-Rudder | Reference only; live inventory fallback |

## SDL_GameControllerDB gamepad mappings

**2297 device-ID mapping rows across 946 distinct product names.** Two generic XInput template rows have no vendor/product IDs, so they are not listed here or used to identify a device. These SDL entries are standard gamepad label and input-mapping references only; they do not provide physical-layout images or prove a joystick profile is recognized. IDs and platforms show the database variants associated with each product name.

Source snapshot commit: `01af257a606ebec9b932f274129c383873bbda67`.

| Product name | Vendor/product IDs | Platforms | Mapping rows |
| --- | --- | --- | ---: |
| * | VID 0x05AC / PID 0x0000 | iOS | 7 |
| 2 In 1 Joystick | VID 0x0E8F / PID 0x0000 | Mac OS X | 1 |
| 3 In 1 Conversion Box | VID 0x0F30 / PID 0x0000<br>VID 0x19FA / PID 0x0000 | Windows | 2 |
| 3dRudder Foot Motion Controller | VID 0x2DFA / PID 0x0000 | Windows | 1 |
| 4Play Adapter | VID 0x16D0 / PID 0x0000 | Windows | 5 |
| 8BitDo 64 | VID 0x2DC8 / PID 0x0000 | Linux, Mac OS X, Windows | 6 |
| 8BitDo Adapter | VID 0x2DC8 / PID 0x0000<br>VID 0x3263 / PID 0x6630 | Android, Linux, Mac OS X, Windows | 4 |
| 8BitDo Adapter 2 | VID 0x2DC8 / PID 0x0000<br>VID 0x6631 / PID 0x6530 | Android, Linux, Mac OS X, Windows | 4 |
| 8BitDo Arcade Stick | VID 0x6134 / PID 0x3031<br>VID 0x6138 / PID 0x6136<br>VID 0x6464 / PID 0x3934<br>VID 0x6F44 / PID 0x4120 | Android | 4 |
| 8BitDo Dogbone | VID 0x2DC8 / PID 0x0000<br>VID 0x3535 / PID 0x3039<br>VID 0x6F44 / PID 0x4420 | Android, Linux, Mac OS X, Windows | 5 |
| 8BitDo F30 | VID 0x8000 / PID 0x0000 | Windows | 1 |
| 8BitDo F30 Arcade Joystick | VID 0x1235 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000 | Windows | 3 |
| 8BitDo F30 Arcade Stick | VID 0x1080 / PID 0x0000 | Windows | 1 |
| 8BitDo F30 Pro | VID 0x2DC8 / PID 0x0000 | Windows | 1 |
| 8BitDo FC30 Pro | VID 0x1002 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x3237 / PID 0x6236 | Android, Linux, Mac OS X, Windows | 7 |
| 8BitDo GameCube | VID 0x2DC8 / PID 0x0000<br>VID 0x6F44 / PID 0x4E20 | Android, Linux, Mac OS X, Windows | 4 |
| 8BitDo Lite | VID 0x6F44 / PID 0x3820 | Android | 1 |
| 8BitDo Lite 2 | VID 0x2DC8 / PID 0x0000<br>VID 0x3637 / PID 0x3163<br>VID 0x6462 / PID 0x3661<br>VID 0x6F44 / PID 0x4C20 | Android, Linux, Mac OS X, Windows | 8 |
| 8BitDo Lite SE | VID 0x2DC8 / PID 0x0000<br>VID 0x6461 / PID 0x3836<br>VID 0x6561 / PID 0x3662<br>VID 0x6F44 / PID 0x4C20 | Android, Linux, Mac OS X, Windows | 8 |
| 8BitDo M30 | VID 0x0CA3 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x3036 / PID 0x6237<br>VID 0x3066 / PID 0x3762<br>VID 0x3139 / PID 0x3062<br>VID 0x3531 / PID 0x3737<br>VID 0x3635 / PID 0x6430<br>VID 0x6134 / PID 0x3636<br>VID 0x6F44 / PID 0x4D20 | Android, Linux, Mac OS X, Windows | 21 |
| 8BitDo M30 Xbox Controller | VID 0x2DC8 / PID 0x0000 | Linux | 1 |
| 8BitDo Micro | VID 0x05AC / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x3532 / PID 0x3561<br>VID 0x6261 / PID 0x6639<br>VID 0x6F44 / PID 0x4D20 | Android, iOS, Linux, Mac OS X, Windows | 9 |
| 8BitDo N30 | VID 0x2DC8 / PID 0x0000<br>VID 0x6132 / PID 0x3334<br>VID 0x6F44 / PID 0x4E20 | Android, Linux, Mac OS X, Windows | 9 |
| 8BitDo N30 Pro | VID 0x2DC8 / PID 0x0000 | Windows | 1 |
| 8BitDo N30 Pro 2 | VID 0x2DC8 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 8 |
| 8BitDo N64 | VID 0x2DC8 / PID 0x0000<br>VID 0x3734 / PID 0x6666<br>VID 0x6F44 / PID 0x4E20 | Android, Linux, Mac OS X, Windows | 8 |
| 8BitDo NEOGEO | VID 0x2DC8 / PID 0x0000<br>VID 0x3363 / PID 0x3733<br>VID 0x3961 / PID 0x6566<br>VID 0x3962 / PID 0x3532<br>VID 0x6F44 / PID 0x4E20 | Android, Linux, Mac OS X, Windows | 9 |
| 8BitDo NES30 | VID 0x1235 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x8000 / PID 0x0000 | Linux, Mac OS X, Windows | 8 |
| 8BitDo NES30 Pro | VID 0x2002 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x3820 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 12 |
| 8BitDo P30 | VID 0x2DC8 / PID 0x0000<br>VID 0x3164 / PID 0x6531<br>VID 0x3364 / PID 0x3539<br>VID 0x6F44 / PID 0x5020 | Android, Linux, Mac OS X, Windows | 9 |
| 8BitDo Pro 2 | VID 0x05AC / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x3134 / PID 0x3864<br>VID 0x6136 / PID 0x6431<br>VID 0x6536 / PID 0x3637<br>VID 0x6F44 / PID 0x3820<br>VID 0x6F44 / PID 0x5020 | Android, iOS, Linux, Mac OS X, Windows | 14 |
| 8BitDo Pro 2 Xbox Controller | VID 0x2DC8 / PID 0x0000 | Linux | 2 |
| 8BitDo Pro 3 | VID 0x2DC8 / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| 8BitDo Receiver | VID 0x2DC8 / PID 0x0000<br>VID 0x3034 / PID 0x6138<br>VID 0x3061 / PID 0x3234<br>VID 0x6F44 / PID 0x3820 | Android, Linux, Mac OS X, Windows | 15 |
| 8BitDo S30 | VID 0x2DC8 / PID 0x0000<br>VID 0x3535 / PID 0x3761<br>VID 0x6F44 / PID 0x5320 | Android, Linux, Mac OS X, Windows | 5 |
| 8BitDo SF30 | VID 0x2DC8 / PID 0x0000 | Windows | 1 |
| 8BitDo SF30 Pro | VID 0x2DC8 / PID 0x0000<br>VID 0x6F64 / PID 0x5320 | Android, Linux, Windows | 8 |
| 8BitDo SFC30 | VID 0x1235 / PID 0x0000<br>VID 0x2810 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x6363 / PID 0x6438 | Android, Linux, Windows | 9 |
| 8Bitdo SFC30 Gamepad | VID 0x2DC8 / PID 0x0000 | Mac OS X | 1 |
| 8BitDo SFC30 Joystick | VID 0x2810 / PID 0x0000 | Mac OS X | 1 |
| 8BitDo SN30 | VID 0x1235 / PID 0x0000<br>VID 0x2DC8 / PID 0x0000<br>VID 0x3230 / PID 0x6431<br>VID 0x3961 / PID 0x6131<br>VID 0x6F44 / PID 0x5320 | Android, Linux, Mac OS X, Windows | 16 |
| 8BitDo SN30 PP | VID 0x6234 / PID 0x6563 | Android | 1 |
| 8BitDo SN30 Pro | VID 0x05AC / PID 0x0000<br>VID 0x2DC8 / PID 0x0000 | Android, iOS, Linux, Mac OS X, Windows | 13 |
| 8BitDo SN30 Pro Plus | VID 0x2DC8 / PID 0x0000<br>VID 0x3139 / PID 0x3833<br>VID 0x3564 / PID 0x3331<br>VID 0x4320 / PID 0x6D6F<br>VID 0x6134 / PID 0x3635<br>VID 0x6665 / PID 0x3232<br>VID 0x6F44 / PID 0x5320 | Android, Linux, Mac OS X, Windows | 13 |
| 8BitDo SN30 Pro+ | VID 0x05AC / PID 0x0000 | iOS | 1 |
| 8BitDo SNES30 | VID 0x1235 / PID 0x0000<br>VID 0x2820 / PID 0x0000 | Android, Linux, Mac OS X | 5 |
| 8BitDo Ultimate | VID 0x2DC8 / PID 0x0000 | Linux, Mac OS X, Windows | 14 |
| 8BitDo Ultimate 2 | VID 0x2DC8 / PID 0x0000 | Linux, Windows | 4 |
| 8BitDo Ultimate 2C | VID 0x2DC8 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 10 |
| 8BitDo Ultimate 3 Xbox Controller | VID 0x2DC8 / PID 0x0000 | Linux | 1 |
| 8BitDo Ultimate C | VID 0x2DC8 / PID 0x0000 | Linux, Mac OS X, Windows | 9 |
| 8BitDo Ultimate C Xbox Controller | VID 0x2DC8 / PID 0x0000 | Linux | 2 |
| 8BitDo Ultimate Mini Wired Xbox Controller | VID 0x2DC8 / PID 0x0000 | Linux | 1 |
| 8BitDo Xbox One SN30 Pro | VID 0x2DC8 / PID 0x0000 | Linux, Windows | 3 |
| 8BitDo Zero | VID 0x05A0 / PID 0x0000<br>VID 0x6131 / PID 0x6564<br>VID 0x6F64 / PID 0x5A20 | Android, Linux, Mac OS X, Windows | 7 |
| 8BitDo Zero 2 | VID 0x2DC8 / PID 0x0000<br>VID 0x3262 / PID 0x3763<br>VID 0x3339 / PID 0x3062<br>VID 0x6362 / PID 0x6661<br>VID 0x6538 / PID 0x3964 | Android, Linux, Mac OS X, Windows | 12 |
| Acme GA02 | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| Acrux | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Acrux Gamepad | VID 0x11C0 / PID 0x0000 | Linux | 1 |
| Acteck AGJ 3200 | VID 0x19FA / PID 0x0000 | Windows | 1 |
| ADT1 | VID 0x18D1 / PID 0x0000 | Windows | 1 |
| Afterglow Deluxe Nintendo Switch Controller | VID 0x0E6F / PID 0x0000 | Linux, Windows | 2 |
| Afterglow Prismatic Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Afterglow Prismatic Controller 048-007-NA | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Afterglow PS3 Controller | VID 0x0E6F / PID 0x0000<br>VID 0x1A34 / PID 0x0000 | Windows | 7 |
| Afterglow Xbox 360 Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Afterglow Xbox Controller | VID 0x0E6F / PID 0x0000<br>VID 0x12AB / PID 0x0000<br>VID 0x1BAD / PID 0x0000 | Windows | 7 |
| Afterglow Xbox One Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Akishop Customs PS360 Fightstick | VID 0x0010 / PID 0x0000 | Linux, Windows | 2 |
| Alienware Dual Compatible Game PlayStation Controller | VID 0x187C / PID 0x0000 | Linux | 1 |
| Alienware Dual Compatible PlayStation Controller | VID 0x187C / PID 0x0000 | Windows | 1 |
| Amazon Fire Controller | VID 0x1949 / PID 0x0000 | Linux | 1 |
| Amazon Luna Controller | VID 0x0171 / PID 0x0000<br>VID 0x1949 / PID 0x0000<br>VID 0x3761 / PID 0x6135 | Android, Linux, Mac OS X, Windows | 7 |
| Anbernic Game Pad | VID 0x1008 / PID 0x0000 | Windows | 1 |
| Anbernic Handheld | VID 0x1008 / PID 0x0000<br>VID 0x2078 / PID 0x2E34 | Android, Linux, Mac OS X | 3 |
| Anbernic RG P01 | VID 0x0502 / PID 0x0000<br>VID 0x3537 / PID 0x0000 | Linux, Mac OS X, Windows | 7 |
| Aquaplus Piece | VID 0x0E19 / PID 0x0000 | Linux, Windows | 2 |
| Arcade | VID 0x0583 / PID 0x0000 | Windows | 1 |
| Arcade Fightstick F300 | VID 0x0079 / PID 0x0000 | Linux | 1 |
| Armor 3 | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| ASCII Seamic Controller | VID 0x0B49 / PID 0x0000 | Windows | 1 |
| Astro C40 TR PS4 Controller | VID 0x9886 / PID 0x0000 | Windows | 1 |
| Astro City Mini | VID 0x0CA3 / PID 0x0000<br>VID 0x206F / PID 0x6963 | Android, Linux, Mac OS X, Windows | 7 |
| ASUS Gamepad | VID 0x0B05 / PID 0x0000 | Linux, Mac OS X | 3 |
| ASUS ROG Kunai 3 | VID 0x0B05 / PID 0x0000 | Linux, Mac OS X, Windows | 6 |
| Atari CX Controller | VID 0x0E6A / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Atari VCS Classic | VID 0x3250 / PID 0x0000 | Mac OS X | 1 |
| Atari VCS Classic Controller | VID 0x3231 / PID 0x3864<br>VID 0x3250 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 8 |
| Atari VCS Modern Controller | VID 0x3250 / PID 0x0000<br>VID 0x3564 / PID 0x3066 | Android, Linux, Mac OS X, Windows | 9 |
| AtGames Legends Gamer Pro | VID 0x0838 / PID 0x0000 | Windows | 1 |
| Austgame GameCube Adapter | VID 0x05E3 / PID 0x0000 | Mac OS X | 1 |
| Austgame Twin Pad | VID 0x05E3 / PID 0x0000 | Linux | 1 |
| AYN Odin | VID 0x4320 / PID 0x6E6F | Android | 1 |
| Backbone One | VID 0x358A / PID 0x0000 | iOS, Linux, Mac OS X, Windows | 14 |
| Backbone One PlayStation Edition | VID 0x358A / PID 0x0000 | Mac OS X | 1 |
| Batarang | VID 0x15E4 / PID 0x0000 | Windows | 1 |
| Batarang PlayStation Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| Battalife Joystick | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Battlefield 4 PS3 Controller | VID 0x0E6F / PID 0x0000 | Windows | 1 |
| BB 070 | VID 0x1BAD / PID 0x0000 | Windows | 1 |
| BDA MOGA XP5-X Plus | VID 0x24C6 / PID 0x0000 | Mac OS X | 2 |
| BDA MOGA XP5X Plus | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| BDA PS4 Fightpad | VID 0x20D6 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Be1 GC101 Controller 1.03 | VID 0x11C2 / PID 0x0000<br>VID 0x11C3 / PID 0x0000 | Linux | 2 |
| Be1 GC101 Xbox 360 Controller | VID 0x045E / PID 0x0000 | Linux | 1 |
| Beitong A1T2 BFM | VID 0x20BC / PID 0x0000 | Linux | 1 |
| Beitong G3 | VID 0x20BC / PID 0x0000 | Windows | 1 |
| Belkin Nostromo N40 | VID 0x050D / PID 0x0000 | Windows | 1 |
| Belkin Nostromo N45 | VID 0x050D / PID 0x0000 | Linux, Windows | 2 |
| Betop 2126F | VID 0x20BC / PID 0x0000 | Windows | 1 |
| Betop AX1 BFM | VID 0x20BC / PID 0x0000 | Linux | 1 |
| Betop BFM | VID 0x20BC / PID 0x0000 | Windows | 1 |
| Betop Controller | VID 0x0079 / PID 0x0000<br>VID 0x11C0 / PID 0x0000<br>VID 0x20BC / PID 0x0000<br>VID 0x8380 / PID 0x0000 | Linux, Windows | 8 |
| BF One | VID 0x0E6F / PID 0x0000 | Windows | 1 |
| Bigben | VID 0x0F30 / PID 0x0000<br>VID 0x146B / PID 0x0000 | Linux, Windows | 3 |
| Bigben Interactive Gamepad | VID 0x146B / PID 0x0000 | Linux | 1 |
| Bigben PS3 Controller | VID 0x146B / PID 0x0000 | Windows | 2 |
| Brook Audio Fighting Board PS3 Controller | VID 0x0C12 / PID 0x0000 | Linux | 1 |
| Brook Audio Fighting Board PS4 Controller | VID 0x0C12 / PID 0x0000 | Linux | 1 |
| Brook Mars PS4 Controller | VID 0x0C12 / PID 0x0000<br>VID 0x3534 / PID 0x3664<br>VID 0x6162 / PID 0x3438 | Android, Linux, Mac OS X, Windows | 8 |
| Brook PS2 Adapter | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Brook Super Converter | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Brook Universal Fighting Board | VID 0x0C12 / PID 0x0000 | Linux | 1 |
| BSP Y04 | VID 0x2563 / PID 0x0000 | Mac OS X, Windows | 2 |
| Buffalo BSGP1601 | VID 0x1DD8 / PID 0x0000 | Linux | 1 |
| Buffalo BSGP1601 Series | VID 0x1DD8 / PID 0x0000 | Windows | 1 |
| Capcom Home Arcade Controller | VID 0x1C5A / PID 0x0000<br>VID 0x1C5B / PID 0x0000 | Windows | 3 |
| ChillStream | VID 0x046D / PID 0x0000 | Windows | 1 |
| Cideko AK08b | VID 0x0583 / PID 0x0000<br>VID 0x20E8 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Clockwork Pi DevTerm | VID 0x1EAF / PID 0x0000 | Linux | 1 |
| Cobra | VID 0x7545 / PID 0x0000 | Windows | 1 |
| Competition Pro | VID 0x040B / PID 0x0000 | Linux, Windows | 2 |
| CoreOrbits GamerPad | VID 0x1D50 / PID 0x0000 | Mac OS X | 1 |
| Cosmic Byte Ares Controller | VID 0x2563 / PID 0x0000 | Linux | 1 |
| CronusMax Adapter | VID 0x054C / PID 0x0000 | Windows | 1 |
| Cthulhu | VID 0x14D8 / PID 0x0000 | Mac OS X, Windows | 3 |
| Cyber Gadget GameCube Controller | VID 0x0926 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Cyborg | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Cyborg V.3 Rumble | VID 0x06A3 / PID 0x0000 | Windows | 1 |
| Cyborg V3 Rumble | VID 0x06A3 / PID 0x0000 | Linux | 1 |
| Cyborg V3 Rumble Pad PlayStation Controller | VID 0x06A3 / PID 0x0000 | Mac OS X | 1 |
| DA Leader | VID 0x06F8 / PID 0x0000 | Windows | 1 |
| Datel Arcade Joystick | VID 0x1C1A / PID 0x0000 | Windows | 1 |
| Defender Game Racer X7 | VID 0x1345 / PID 0x0000 | Windows | 1 |
| Dual Box Wii | VID 0x1D79 / PID 0x0000 | Windows | 1 |
| Dual Box Wii Classic Adapter | VID 0x1D79 / PID 0x0000 | Linux, Mac OS X | 2 |
| Dual Plus PlayStation Adapter | VID 0x1A15 / PID 0x0000 | Windows | 1 |
| Dual Power | VID 0x044F / PID 0x0000 | Windows | 1 |
| Dual Power 3 | VID 0x044F / PID 0x0000 | Windows | 1 |
| Dual Trigger | VID 0x044F / PID 0x0000 | Windows | 1 |
| Dual Vibration Joystick | VID 0x12BD / PID 0x0000 | Windows | 1 |
| DualForce | VID 0x11FF / PID 0x0000 | Windows | 1 |
| EA Sports PS3 Controller | VID 0x0E6F / PID 0x0000 | Linux, Windows | 2 |
| Easy Grip | VID 0x04FC / PID 0x0000 | Windows | 1 |
| EasySMX | VID 0x11C1 / PID 0x0000 | Linux | 1 |
| EasySMX Controller | VID 0x20BC / PID 0x0000 | Windows | 1 |
| EasySMX ESM-9101 | VID 0x2F24 / PID 0x0000 | Linux | 1 |
| Elecom DUX60 MMO | VID 0x056E / PID 0x0000 | Windows | 1 |
| Elecom Gamepad | VID 0x05B8 / PID 0x0000 | Windows | 2 |
| Elecom JC-U609 | VID 0x0009 / PID 0x0100 | Windows | 1 |
| Elecom JC-U909Z | VID 0x0012 / PID 0x0000 | Windows | 1 |
| Elecom JC-U911 | VID 0x0012 / PID 0x0000 | Windows | 1 |
| Elecom JC-W01U | VID 0x056E / PID 0x0000<br>VID 0x3134 / PID 0x6561<br>VID 0x6169 / PID 0x4A20 | Android, Mac OS X | 3 |
| Elecom P301U PlayStation Adapter | VID 0x056E / PID 0x0000 | Windows | 1 |
| Elecom PlayStation Adapter | VID 0x0925 / PID 0x0000 | Windows | 1 |
| Elecom U1012 | VID 0x1241 / PID 0x0000 | Windows | 1 |
| Elecom U3613M | VID 0x056E / PID 0x0000 | Linux, Windows | 2 |
| Elecom U3912T | VID 0x056E / PID 0x0000 | Windows | 1 |
| Elecom U4013S | VID 0x056E / PID 0x0000 | Windows | 1 |
| Elecom U4113 | VID 0x056E / PID 0x0000 | Windows | 1 |
| Elecom U4113S | VID 0x056E / PID 0x0000 | Windows | 1 |
| Elecom W01U | VID 0x056E / PID 0x0000 | Linux, Windows | 2 |
| Eliminator AfterShock | VID 0x047D / PID 0x0000 | Linux, Windows | 2 |
| Elite | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| EMS Production PS2 Adapter | VID 0x0B43 / PID 0x0000 | Linux, Windows | 2 |
| EMS TrioLinker Plus II | VID 0x2006 / PID 0x0000 | Windows | 1 |
| ESM 9110 | VID 0x2F24 / PID 0x0000 | Windows | 1 |
| Essential | VID 0x1C10 / PID 0x0000 | Windows | 1 |
| Evo VR | VID 0x3665 / PID 0x6335 | Android | 1 |
| EXEQ | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| EXEQ RF Gamepad | VID 0x1A34 / PID 0x0000 | Windows | 1 |
| Faceoff Deluxe Nintendo Switch Controller | VID 0x0E6F / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Faceoff Deluxe Pro Nintendo Switch Controller | VID 0x0E6F / PID 0x0000 | Linux, Windows | 2 |
| Faceoff Pro Nintendo Switch Controller | VID 0x0E6F / PID 0x0000 | Linux, Windows | 2 |
| FC30 Pro | VID 0x1002 / PID 0x0000 | Windows | 1 |
| FC801 | VID 0x0411 / PID 0x0000 | Windows | 1 |
| FF GP1 | VID 0x2185 / PID 0x0000 | Linux, Windows | 2 |
| Fightpad | VID 0x1BAD / PID 0x0000 | Windows | 2 |
| Fightpad TE | VID 0x1BAD / PID 0x0000 | Windows | 1 |
| Final Fantasy XIV Online Controller | VID 0x2185 / PID 0x0000 | Windows | 1 |
| Firestorm | VID 0x06F8 / PID 0x0000 | Windows | 1 |
| Firestorm 2 | VID 0x07B5 / PID 0x0000 | Windows | 1 |
| Firestorm D3 | VID 0x07B5 / PID 0x0000 | Windows | 1 |
| Flydigi Apex | VID 0x04B4 / PID 0x0000 | Windows | 1 |
| Flydigi APEX 4 | VID 0x04B4 / PID 0x0000 | Linux | 1 |
| Flydigi Direwolf 4 | VID 0x37D7 / PID 0x0000 | Linux | 1 |
| Flydigi Vader 2 | VID 0x04B4 / PID 0x0000<br>VID 0x1915 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 10 |
| Flydigi Vader 5 Pro | VID 0xFADE / PID 0x0000 | Linux | 1 |
| Flydigi Vader 5S Pro | VID 0x37D7 / PID 0x0000 | Windows | 1 |
| Game VIB Joystick | VID 0xF766 / PID 0x0000 | Windows | 1 |
| GameCube Adapter | VID 0x0079 / PID 0x0000<br>VID 0x057E / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| GameCube Controller | VID 0x0079 / PID 0x0000<br>VID 0x0926 / PID 0x0000<br>VID 0x0B43 / PID 0x0000<br>VID 0x1A34 / PID 0x0000 | Windows | 4 |
| GameForce Controller | VID 0x0003 / PID 0x0000 | Linux | 1 |
| Gamepad 3 Turbo | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| GameSir Cyclone 2 | VID 0x3537 / PID 0x0000 | Linux | 1 |
| GameSir G3 | VID 0x05AC / PID 0x0000 | Windows | 1 |
| GameSir G3w | VID 0x05AC / PID 0x0000<br>VID 0x20BC / PID 0x0000 | Android, Linux, Windows | 4 |
| GameSir G4 | VID 0x05AC / PID 0x0000 | Windows | 2 |
| GameSir G4 Pro | VID 0x8555 / PID 0x0000 | Linux | 1 |
| GameSir G4s | VID 0x05AC / PID 0x0000 | Linux | 1 |
| Gamesir G5 | VID 0x05AC / PID 0x0000 | Linux, Windows | 2 |
| GameSir G7 Pro | VID 0x3537 / PID 0x0000 | Mac OS X, Windows | 3 |
| GameSir K1 | VID 0x3537 / PID 0x0000 | Linux | 1 |
| GameSir Kaleid Flux | VID 0x3537 / PID 0x0000 | Linux | 1 |
| GameSir Nova Lite | VID 0x3537 / PID 0x0000 | Mac OS X | 2 |
| GameSir T3 2.02 | VID 0x05AC / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| GameSir T4 Kaleid | VID 0x3537 / PID 0x0000 | Linux, Windows | 2 |
| GameSir T4w | VID 0x20BC / PID 0x0000 | Linux | 1 |
| GameSir Tegenaria Lite | VID 0x3537 / PID 0x0000 | Linux, Windows | 2 |
| GameSir X4A Xbox Controller | VID 0x3537 / PID 0x0000 | Mac OS X | 1 |
| GameSir X5 Lite | VID 0x3537 / PID 0x0000 | Android, Windows | 2 |
| Gamester | VID 0x0E4C / PID 0x0000 | Windows | 1 |
| GameStick Controller | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| GameStop | VID 0x5347 / PID 0x0000 | Windows | 1 |
| Gamestop BB070 X360 Controller | VID 0x1BAD / PID 0x0000 | Mac OS X | 1 |
| GameStop Gamepad | VID 0x5347 / PID 0x4720 | Linux, Mac OS X | 2 |
| Gamestop Logic3 Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| GameStop PS4 Fun Controller | VID 0x11C0 / PID 0x0000 | Mac OS X, Windows | 2 |
| GameStop Xbox 360 Controller | VID 0x0E6F / PID 0x0000 | Mac OS X | 1 |
| Gametel GT004 01 | VID 0x25B6 / PID 0x0000 | Windows | 1 |
| GameWare PC Control Pad | VID 0x11FF / PID 0x0000 | Mac OS X | 1 |
| Gamo2 Divaller | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| Gasia PlayStation Gamepad | VID 0x0E8F / PID 0x0000 | Linux | 1 |
| Gator Claw | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Genius | VID 0x0583 / PID 0x0000 | Windows | 1 |
| Genius Maxfire Blaze 3 | VID 0x0583 / PID 0x0000 | Windows | 1 |
| Genius Maxfire Grandias 12 | VID 0x1345 / PID 0x0000 | Linux, Windows | 2 |
| Genius MaxFire Grandias 12V | VID 0x1A5C / PID 0x0000 | Windows | 1 |
| GGE909 Recoil | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Gioteck PlayStation Controller | VID 0x25F0 / PID 0x0000 | Windows | 1 |
| Gioteck PS3 Controller | VID 0x25F0 / PID 0x0000 | Linux, Windows | 3 |
| Gioteck VX2 PlayStation Controller | VID 0x25F0 / PID 0x0000 | Windows | 2 |
| Gioteck VX2 PS3 Controller | VID 0x25F0 / PID 0x0000 | Linux | 1 |
| GO-Advance Controller | VID 0x484B / PID 0x0000 | Linux | 2 |
| GO-Super Gamepad | VID 0x484B / PID 0x0000 | Linux | 1 |
| Goodbetterbest Controller | VID 0x25F0 / PID 0x0000 | Linux | 1 |
| Google Nexus | VID 0x3365 / PID 0x6333 | Android | 1 |
| Google Stadia Controller | VID 0x18D1 / PID 0x0000<br>VID 0x3935 / PID 0x3935<br>VID 0x6169 / PID 0x384E<br>VID 0x656C / PID 0x4C20 | Android, Linux, Mac OS X, Windows | 7 |
| GP XID | VID 0x044F / PID 0x0000 | Windows | 1 |
| GPD Win | VID 0x0079 / PID 0x0000 | Windows | 1 |
| GPD Win 2 Controller | VID 0x0079 / PID 0x0000 | Linux | 1 |
| GPD Win Max 2 6800U Controller | VID 0x045E / PID 0x0000 | Linux | 1 |
| GPD XD Plus | VID 0x02D6 / PID 0x0000 | Android | 2 |
| GPX | VID 0x24C6 / PID 0x0000 | Windows | 1 |
| Gravis Destroyer Tilt | VID 0x047D / PID 0x0000 | Windows | 1 |
| Gravis Eliminator Pro | VID 0x047D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Gravis GamePad Pro | VID 0x0428 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Gravis Xterminator Force | VID 0x047D / PID 0x0000 | Linux | 1 |
| GreenAsia | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| GreenAsia Electronics Controller | VID 0x0E8F / PID 0x0000 | Linux | 1 |
| GreenAsia Joystick | VID 0x0E8F / PID 0x0000 | Linux, Mac OS X | 2 |
| GS Gamepad | VID 0x5347 / PID 0x6720 | Linux | 1 |
| GT VX2 | VID 0x25F0 / PID 0x0000 | Linux | 1 |
| GT2a | VID 0x05AC / PID 0x0000 | Windows | 1 |
| GuliKit KingKong2 Pro Nintendo Switch Controller | VID 0x0079 / PID 0x0000 | Mac OS X | 2 |
| Hama Scorpad | VID 0x1A34 / PID 0x0000 | Windows | 1 |
| Hand Held Legend GC Ultimate | VID 0x2E8A / PID 0x0000 | Linux, Windows | 2 |
| Hand Held Legend ProGCC | VID 0x2E8A / PID 0x0000 | Linux, Windows | 2 |
| Hatsune Miku Sho PS3 Controller | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Havit HV G60 | VID 0x0810 / PID 0x0000 | Windows | 1 |
| HEXT | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hidromancer Controller | VID 0xDEAD / PID 0x0000 | Linux | 1 |
| HitBox Edition Cthulhu | VID 0x14D8 / PID 0x0000 | Windows | 1 |
| HitBox PS3 PC Analog Mode | VID 0x14D8 / PID 0x0000 | Linux | 1 |
| HJC Gamepad | VID 0x11C9 / PID 0x0000 | Linux | 1 |
| HJD X | VID 0x2563 / PID 0x0000 | Windows | 1 |
| Hori Battle | VID 0x6165 / PID 0x6631 | Android | 1 |
| Hori DOA | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori EDGE 301 | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Hori Fighting Commander | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Hori Fighting Commander 2016 PS3 Controller | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fighting Commander 3 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fighting Commander 3 Pro | VID 0x0F0D / PID 0x0000<br>VID 0x3434 / PID 0x6533<br>VID 0x4320 / PID 0x2E4F | Android, Mac OS X, Windows | 4 |
| Hori Fighting Commander 4 PS3 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Hori Fighting Commander 4 PS4 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Hori Fighting Commander 5 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fighting Commander Octa | VID 0x0F0D / PID 0x0000 | Windows | 2 |
| Hori Fighting Commander Octa Xbox One | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Hori Fighting Commander PS3 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Hori Fighting Commander Xbox 360 Controller | VID 0x0F0D / PID 0x0000 | Linux, Windows | 3 |
| Hori Fighting Stick Mini | VID 0x0F0D / PID 0x0000<br>VID 0x1A34 / PID 0x0000 | Linux, Mac OS X | 2 |
| Hori Fighting Stick mini 4 PS3 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Hori Fighting Stick mini 4 PS4 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Hori Fightstick | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fightstick 3 | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Hori Fightstick 3W | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fightstick 4 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fightstick EX2 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fightstick Mini | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fightstick Mini 3 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Fightstick V3 | VID 0x0F0D / PID 0x0000 | Windows | 2 |
| Hori Fightstick VX | VID 0x1BAD / PID 0x0000 | Linux | 1 |
| Hori Gem Pad 3 | VID 0x0F0D / PID 0x0000<br>VID 0x4320 / PID 0x2E4F | Android, Linux, Mac OS X | 3 |
| Hori Grip TAC4 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Hatsune Miku 39S | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Hori Miku Project Diva X HD PS4 Controller | VID 0x0F0D / PID 0x0000 | Windows | 2 |
| Hori Mini Hatsune Miku FT | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Pad 3 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Pad 3 Turbo | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Pad A | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Pad EX Turbo 2 | VID 0x1BAD / PID 0x0000 | Linux | 1 |
| Hori PC Engine Mini Controller | VID 0x0F0D / PID 0x0000<br>VID 0x6664 / PID 0x3161 | Android, Linux, Mac OS X, Windows | 4 |
| Hori Pokken Tournament DX Pro | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Hori PS4 Controller Light | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro 3 | VID 0x0F0D / PID 0x0000<br>VID 0x6532 / PID 0x6362 | Android, Linux, Windows | 4 |
| Hori Real Arcade Pro 3P | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro 3W | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro 4 | VID 0x0F0D / PID 0x0000 | Linux, Windows | 6 |
| Hori Real Arcade Pro 4 VLX | VID 0x0F0D / PID 0x0000 | Windows | 2 |
| Hori Real Arcade Pro EXSE | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Hori Real Arcade Pro for Nintendo Switch | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X | 2 |
| Hori Real Arcade Pro N3 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro N4 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro P4 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro S | VID 0x0F0D / PID 0x0000 | Windows | 2 |
| Hori Real Arcade Pro V3 | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro V4 | VID 0x0F0D / PID 0x0000 | Windows | 2 |
| Hori Real Arcade Pro VHS | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Real Arcade Pro VX | VID 0x0F0D / PID 0x0000<br>VID 0x1BAD / PID 0x0000 | Windows | 2 |
| Hori Split Pad Fit | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X | 2 |
| Hori Switch Split Pad Pro | VID 0x0F0D / PID 0x0000<br>VID 0x3935 / PID 0x3964 | Android, Linux, Mac OS X | 3 |
| Hori TAC Pro | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Hori Taiko Controller | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad 3TP | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad 3W | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad 4 FPS | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad 4 PS3 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Horipad 4 PS4 Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Horipad A | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad EXT2 | VID 0x1BAD / PID 0x0000 | Windows | 1 |
| Horipad FPS Plus 4 | VID 0x0F0D / PID 0x0000 | Mac OS X | 1 |
| Horipad Mini 4 | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Horipad Nintendo Switch Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Horipad O Nintendo Switch 2 Controller | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad One | VID 0x0F0D / PID 0x0000 | Linux, Windows | 2 |
| Horipad Steam | VID 0x0F0D / PID 0x0000 | Linux, Windows | 3 |
| Horipad Switch | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Horipad Switch Controller | VID 0x0F0D / PID 0x0000 | Linux, Mac OS X | 2 |
| Horipad Switch Pro Controller | VID 0x6235 / PID 0x6538 | Android | 1 |
| HuiJia GameCube Adapter | VID 0x1A34 / PID 0x0000 | Linux | 1 |
| Hyperkin Admiral N64 Controller | VID 0x2E24 / PID 0x0000<br>VID 0x3135 / PID 0x3531<br>VID 0x6B72 / PID 0x6E69 | Android, Linux, Windows | 4 |
| Hyperkin Competitor | VID 0x2E24 / PID 0x0000 | Linux | 1 |
| Hyperkin N64 Adapter | VID 0x0079 / PID 0x0000<br>VID 0x2E24 / PID 0x0000<br>VID 0x3536 / PID 0x6662<br>VID 0x6157 / PID 0x206E | Android, Linux, Mac OS X, Windows | 8 |
| Hyperkin RetroN Sq | VID 0x2E24 / PID 0x0000 | Windows | 1 |
| Hyperkin Scout | VID 0x2F24 / PID 0x0000 | Windows | 1 |
| Hyperkin Scout Premium SNES Controller | VID 0x2E24 / PID 0x0000 | Windows | 1 |
| Hyperkin Trooper 2 | VID 0x2E24 / PID 0x0000 | Linux, Windows | 2 |
| Hyperkin X91 | VID 0x2E24 / PID 0x0000 | Linux | 1 |
| HyperX Clutch | VID 0x03F0 / PID 0x0000 | Linux, Windows | 3 |
| iBuffalo AC02 Arcade Joystick | VID 0x1DD8 / PID 0x0000 | Windows | 1 |
| iBuffalo BSGP1204 Series | VID 0x1DD8 / PID 0x0000 | Windows | 1 |
| iBuffalo BSGP1204P Series | VID 0x1DD8 / PID 0x0000 | Windows | 1 |
| iBuffalo SNES Controller | VID 0x0583 / PID 0x0000 | Android | 1 |
| iBuffalo Super Famicom Controller | VID 0x0583 / PID 0x0000<br>VID 0x2D32 / PID 0x7861 | Android, Linux, Mac OS X | 3 |
| icedragon.io STAC Dance Pad | VID 0x04D8 / PID 0x0000 | Linux | 2 |
| icedragon.io STAC2 Dance Pad | VID 0x2E8A / PID 0x0000 | Linux | 2 |
| iCode Retro Adapter | VID 0x0E8F / PID 0x0000 | Linux | 1 |
| iDroidCon | VID 0x0A5C / PID 0x0000 | Windows | 1 |
| iDroidCon Controller | VID 0x6469 / PID 0x0000<br>VID 0x6469 / PID 0x6F72 | Linux, Windows | 2 |
| iGUGU Gamecore | VID 0x1D51 / PID 0x0000 | Windows | 1 |
| Impact | VID 0x07B5 / PID 0x0000 | Linux | 1 |
| Impact Black | VID 0x07B5 / PID 0x0000 | Windows | 1 |
| IMS PCU0 | VID 0x04D8 / PID 0x0000 | Linux | 1 |
| Injustice PS3 Fightstick | VID 0x0E6F / PID 0x0000 | Windows | 1 |
| InterAct ActionPad | VID 0x0583 / PID 0x0000 | Windows | 1 |
| InterAct AxisPad | VID 0x05EF / PID 0x0000<br>VID 0x05FD / PID 0x0000<br>VID 0x0C12 / PID 0x0000 | Linux, Mac OS X, Windows | 5 |
| Interact GoPad | VID 0x05FD / PID 0x0000<br>VID 0x3236 / PID 0x3961 | Android, Linux, Mac OS X, Windows | 4 |
| InterAct Hammerhead | VID 0x05FD / PID 0x0000 | Windows | 1 |
| InterAct Hammerhead FX | VID 0x05FD / PID 0x0000<br>VID 0x2E44 / PID 0x4920 | Android, Linux, Windows | 4 |
| InterAct ProPad | VID 0x05FD / PID 0x0000 | Windows | 1 |
| Ipega Controller | VID 0x05AC / PID 0x0000 | Windows | 1 |
| Ipega PG 9069 | VID 0x1949 / PID 0x0000 | Linux | 1 |
| Ipega PG 9099 | VID 0x2563 / PID 0x0000 | Linux | 1 |
| Ipega PG9023 | VID 0x1949 / PID 0x0000 | Windows | 1 |
| Ipega PG9087 | VID 0x1949 / PID 0x0000 | Windows | 1 |
| Ipega PG9099 | VID 0x1949 / PID 0x0000 | Linux | 1 |
| Ipega PG9118 | VID 0x1949 / PID 0x0000 | Linux | 1 |
| Jess Tech Colour Rumble Pad | VID 0x0F30 / PID 0x0000 | Linux | 1 |
| Jess Tech Dual Analog Pad | VID 0x0F30 / PID 0x0000 | Android | 1 |
| Jess Tech Dual Analog Rumble | VID 0x0F30 / PID 0x0000 | Linux | 1 |
| Jess Tech GGE909 PC Recoil | VID 0x0F30 / PID 0x0000 | Linux | 1 |
| Jess Technology Controller | VID 0x22BA / PID 0x0000 | Linux | 1 |
| Joypad Adapter | VID 0x0925 / PID 0x0000 | Windows | 1 |
| Joypad Alpha Shock | VID 0x12BD / PID 0x0000 | Linux, Windows | 2 |
| Joytech JS-112 | VID 0x018B / PID 0x0000 | Windows | 1 |
| JPD FFB | VID 0x11FF / PID 0x0000 | Windows | 1 |
| JYS Aapter | VID 0x3636 / PID 0x3238 | Android | 1 |
| JYS Adapter | VID 0x2F24 / PID 0x0000<br>VID 0x3538 / PID 0x6639 | Android, Linux, Mac OS X, Windows | 6 |
| KADE | VID 0x10C4 / PID 0x0000 | Windows | 1 |
| Keio | VID 0x8282 / PID 0x0000 | Windows | 1 |
| KidzPlay Adventure PlayStation Controller | VID 0xACC4 / PID 0x0000 | Windows | 1 |
| King PS3 Controller | VID 0x0079 / PID 0x0000 | Windows | 1 |
| Leadership | VID 0x12BD / PID 0x0000 | Windows | 1 |
| LeadJoy Xeno Plus | VID 0x4131 / PID 0x0000 | Linux | 1 |
| Logic3 | VID 0x0E6F / PID 0x0000<br>VID 0x0E8F / PID 0x0000 | Windows | 3 |
| Logic3 Afterglow Xbox Series Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Logic3 Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Logic3 Gamepad | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Logitech ChillStream | VID 0x046D / PID 0x0000 | Linux, Windows | 3 |
| Logitech Controller | VID 0x046D / PID 0x0000 | Mac OS X | 1 |
| Logitech Cordless Precision | VID 0x046D / PID 0x0000 | Windows | 1 |
| Logitech Cordless RumblePad 2 | VID 0x046D / PID 0x0000 | Mac OS X | 1 |
| Logitech Dual Action | VID 0x046D / PID 0x0000 | Linux, Mac OS X, Windows | 6 |
| Logitech F310 | VID 0x046D / PID 0x0000<br>VID 0x3533 / PID 0x6461 | Android, Linux, Mac OS X, Windows | 4 |
| Logitech F510 | VID 0x046D / PID 0x0000 | Linux, Mac OS X, Windows | 5 |
| Logitech F710 | VID 0x046D / PID 0x0000<br>VID 0x3233 / PID 0x3230<br>VID 0x3639 / PID 0x6261<br>VID 0x6574 / PID 0x6863 | Android, Linux, Mac OS X, Windows | 9 |
| Logitech G Cloud | VID 0x3837 / PID 0x6364 | Android | 1 |
| Logitech Precision | VID 0x046D / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Logitech RumblePad 2 | VID 0x046D / PID 0x0000<br>VID 0x6639 / PID 0x3134 | Android, Linux, Mac OS X | 4 |
| Logitech WingMan | VID 0x046D / PID 0x0000 | Windows | 1 |
| Logitech WingMan Action Pad | VID 0x046D / PID 0x0000 | Windows | 1 |
| Logitech WingMan Cordless | VID 0x046D / PID 0x0000 | Windows | 1 |
| Logitech WingMan RumblePad | VID 0x046D / PID 0x0000 | Linux, Windows | 3 |
| Luna Controller | VID 0x4720 / PID 0x6D61<br>VID 0x6E6F / PID 0x4720 | Android | 2 |
| Lynx | VID 0x0738 / PID 0x0000 | Windows | 1 |
| M64 Pro Controller | VID 0x374E / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Macally | VID 0x2222 / PID 0x0000 | Windows | 1 |
| Mad Catz Alpha PS3 Fightstick | VID 0x0738 / PID 0x0000 | Linux, Windows | 2 |
| Mad Catz Alpha PS4 Fightstick | VID 0x0738 / PID 0x0000 | Linux | 1 |
| Mad Catz Arcade TES Plus PS3 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz Arcade TES PS3 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz CTRLR | VID 0x0738 / PID 0x0000 | Linux, Windows | 3 |
| Mad Catz Fightpad | VID 0x0738 / PID 0x0000 | Linux | 1 |
| Mad Catz Fightpad Pro PS3 Controller | VID 0x0738 / PID 0x0000 | Linux, Windows | 2 |
| Mad Catz Fightpad Pro PS4 Controller | VID 0x0738 / PID 0x0000 | Linux, Windows | 2 |
| Mad Catz Fightpad SFxT | VID 0x1BAD / PID 0x0000 | Linux | 1 |
| Mad Catz Fightstick TE | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz Joystick | VID 0x0738 / PID 0x0000 | Linux | 2 |
| Mad Catz Micro CTRLR | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz PlayStation Brawlpad | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz PlayStation Fightstick | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz PS3 Controller | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz PS3 Fightpad Pro | VID 0x0738 / PID 0x0000 | Mac OS X | 1 |
| Mad Catz PS3 Fightstick | VID 0x0738 / PID 0x0000 | Linux | 1 |
| Mad Catz PS3 Fightstick TES Plus | VID 0x0738 / PID 0x0000 | Mac OS X | 1 |
| Mad Catz PS4 Fightpad Pro | VID 0x0738 / PID 0x0000 | Mac OS X | 1 |
| Mad Catz PS4 Fightstick | VID 0x0738 / PID 0x0000 | Linux | 1 |
| Mad Catz PS4 Fightstick TES Plus | VID 0x0738 / PID 0x0000 | Mac OS X | 1 |
| Mad Catz SFIV PS3 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz SFV Arcade Alpha PS4 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz Street Fighter 4 Xbox 360 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mad Catz TE2 PS3 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 2 |
| Mad Catz TE2 PS4 Fightstick | VID 0x0738 / PID 0x0000 | Windows | 2 |
| Mad Catz TES PS3 Fightstick | VID 0x0738 / PID 0x0000 | Linux, Windows | 2 |
| Mad Catz TES PS4 Fightstick | VID 0x0738 / PID 0x0000 | Linux, Windows | 2 |
| Mad Catz Xbox 360 Controller | VID 0x0738 / PID 0x0000<br>VID 0x1BAD / PID 0x0000 | Linux | 3 |
| Magic NS | VID 0x3562 / PID 0x3239<br>VID 0x3939 / PID 0x3835<br>VID 0x6334 / PID 0x6266 | Android | 3 |
| Manba One | VID 0x1949 / PID 0x0000 | Mac OS X | 1 |
| Manta DualShock 2 | VID 0x0C12 / PID 0x0000 | Linux | 1 |
| Marvo GT-004 | VID 0x0079 / PID 0x0000 | Mac OS X | 1 |
| Matricom | VID 0x062A / PID 0x0000 | Windows | 1 |
| MaxJoypad Virtual Gamepad | VID 0x009F / PID 0x0000 | Windows | 1 |
| Mayflash Adapter | VID 0x0E8F / PID 0x0000 | Linux, Mac OS X | 2 |
| Mayflash Arcade Stick | VID 0x0925 / PID 0x0000 | Windows | 1 |
| Mayflash F101 | VID 0x2F24 / PID 0x0000 | Windows | 1 |
| Mayflash F300 Arcade Joystick | VID 0x0079 / PID 0x0000 | Windows | 1 |
| Mayflash F300 Elite Arcade Joystick | VID 0x2F24 / PID 0x0000 | Windows | 1 |
| Mayflash GameCube Adapter | VID 0x0079 / PID 0x0000<br>VID 0x616C / PID 0x6873 | Android, Linux, Mac OS X, Windows | 4 |
| Mayflash GameCube Controller | VID 0x0079 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Mayflash Magic NS | VID 0x0079 / PID 0x0000<br>VID 0x20D6 / PID 0x0000<br>VID 0x2F24 / PID 0x0000 | Linux, Mac OS X, Windows | 9 |
| Mayflash Magic S Pro | VID 0x2F24 / PID 0x0000 | Linux | 1 |
| Mayflash N64 Adapter | VID 0x0079 / PID 0x0000<br>VID 0x0E8F / PID 0x0000<br>VID 0x2F24 / PID 0x0000<br>VID 0x3863 / PID 0x3838<br>VID 0x6F72 / PID 0x6C6C | Android, Windows | 6 |
| Mayflash Saturn Adapter | VID 0x0E8F / PID 0x0000<br>VID 0x6169 / PID 0x2020<br>VID 0x6339 / PID 0x3864 | Android, Linux, Mac OS X, Windows | 5 |
| Mayflash Wii Classic Adapter | VID 0x0925 / PID 0x0000<br>VID 0x702D / PID 0x776F | Android, Linux, Mac OS X, Windows | 4 |
| Mayflash Wii DolphinBar | VID 0x0079 / PID 0x0000<br>VID 0x3664 / PID 0x3066 | Android, Linux, Mac OS X, Windows | 4 |
| Mayflash Wii U Pro Adapter | VID 0x0079 / PID 0x0000<br>VID 0x6239 / PID 0x3733 | Android, Linux, Mac OS X, Windows | 5 |
| Mega Drive | VID 0x3239 / PID 0x6561<br>VID 0x3866 / PID 0x6362<br>VID 0x6633 / PID 0x3633 | Android | 3 |
| Mega Drive Controller | VID 0x0079 / PID 0x0000<br>VID 0x16C0 / PID 0x0000 | Windows | 3 |
| Mega World Logic 3 Controller | VID 0x07B5 / PID 0x0000 | Linux | 2 |
| MFi Extended Gamepad | VID 0x6D61 / PID 0x7065 | iOS | 1 |
| MFi Gamepad | VID 0x6D61 / PID 0x7065 | iOS | 1 |
| Microntek Joystick | VID 0x0078 / PID 0x0000 | Linux | 1 |
| Microsoft Dual Strike | VID 0x045E / PID 0x0000<br>VID 0x3132 / PID 0x3732 | Android, Linux, Mac OS X, Windows | 4 |
| Microsoft SideWinder | VID 0x045E / PID 0x0000 | Linux, Mac OS X, Windows | 6 |
| Microsoft SideWinder Freestyle Pro | VID 0x045E / PID 0x0000 | Linux, Windows | 2 |
| Microsoft SideWinder Plug and Play | VID 0x045E / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Microsoft SideWinder Pro | VID 0x3861 / PID 0x3334 | Android | 1 |
| Microsoft Xbox 360 Controller | VID 0x045E / PID 0x0000 | Linux | 4 |
| Microsoft Xbox Controller | VID 0x045E / PID 0x0000 | Linux | 2 |
| Microsoft Xbox One Controller | VID 0x045E / PID 0x0000 | Linux | 7 |
| Microsoft Xbox One Elite | VID 0x045E / PID 0x0000 | Linux | 1 |
| Microsoft Xbox One Elite 2 | VID 0x045E / PID 0x0000 | Linux | 4 |
| Microsoft Xbox Series Controller | VID 0x045E / PID 0x0000<br>VID 0x3635 / PID 0x3930 | Android, Linux | 5 |
| Miller Lite Cantroller | VID 0x0D28 / PID 0x0000 | Windows | 1 |
| Miroof Virtual Gamepad | VID 0x0003 / PID 0x0000 | Linux | 1 |
| MLG | VID 0x1BAD / PID 0x0000 | Windows | 1 |
| MLG Fightstick TE | VID 0x1BAD / PID 0x0000 | Windows | 1 |
| MLG PS3 Controller | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Mobapad Chitu HD | VID 0x0079 / PID 0x0000<br>VID 0x1949 / PID 0x0000<br>VID 0x2345 / PID 0x0000<br>VID 0x4150 / PID 0x2044 | Android, Linux, Mac OS X, Windows | 5 |
| Mocute 053X | VID 0x4554 / PID 0x302D<br>VID 0x4F4D / PID 0x5543 | Android, Linux | 2 |
| Mocute 053X M59 | VID 0x04E8 / PID 0x0000 | Linux | 1 |
| Mocute 054X | VID 0x4F4D / PID 0x5543 | Linux | 1 |
| Mocute M053 | VID 0x3066 / PID 0x6361<br>VID 0x6137 / PID 0x6263<br>VID 0xFFFF / PID 0x0000 | Android, Windows | 3 |
| Moga 2 | VID 0x20D6 / PID 0x0000 | Linux, Windows | 2 |
| Moga Pro | VID 0x20D6 / PID 0x0000 | Linux, Windows | 3 |
| Moga Pro 2 | VID 0x20D6 / PID 0x0000 | Linux, Mac OS X | 2 |
| Moga XP5A Plus | VID 0x24C6 / PID 0x0000 | Linux, Mac OS X, Windows | 6 |
| Moga XP5X Plus | VID 0x24C6 / PID 0x0000 | Linux, Windows | 3 |
| MP 8866 Super Dual Box | VID 0x0925 / PID 0x0000 | Windows | 1 |
| MP8866 Super Dual Box | VID 0x0925 / PID 0x0000 | Linux | 1 |
| MSI GC20 V2 | VID 0x045E / PID 0x0000 | Linux | 1 |
| MUSIA PlayStation 2 Input Display | VID 0x1209 / PID 0x0000 | Windows | 1 |
| N64 Adaptoid | VID 0x06F7 / PID 0x0000 | Linux, Windows | 2 |
| Nacon Asymmetric PS4 Controller | VID 0x146B / PID 0x0000 | Linux | 1 |
| Nacon GC100 | VID 0x3285 / PID 0x0000 | Linux | 2 |
| Nacon GC100XF | VID 0x11C9 / PID 0x0000 | Windows | 1 |
| Nacon GC101 1.03 | VID 0x11C2 / PID 0x0000 | Windows | 1 |
| Nacon GC400ES | VID 0x146B / PID 0x0000 | Linux, Windows | 2 |
| Nacon MGX Pro | VID 0x3285 / PID 0x0000 | Linux | 1 |
| Nacon Revolution 3 PS4 Controller | VID 0x146B / PID 0x0000 | Windows | 1 |
| Nacon Revolution 5 Pro | VID 0x3285 / PID 0x0000 | Linux, Windows | 6 |
| Nacon Revolution Infinity PS4 Controller | VID 0x146B / PID 0x0000 | Windows | 1 |
| Nacon Revolution Unlimited Pro Controller | VID 0x146B / PID 0x0000 | Windows | 1 |
| Nacon Revolution X Unlimited | VID 0x3285 / PID 0x0000 | Mac OS X | 1 |
| Natec Genesis P44 | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Nebular | VID 0x12BD / PID 0x0000 | Windows | 1 |
| NeGcon Adapter | VID 0x03EB / PID 0x0000 | Windows | 1 |
| NEO SE | VID 0x0738 / PID 0x0000 | Windows | 1 |
| NeoGeo mini PAD Controller | VID 0x2563 / PID 0x0000 | Mac OS X | 1 |
| NeoGeo PS3 Controller | VID 0x1F4F / PID 0x0000 | Linux | 1 |
| NeoGeo X Arcade Stick | VID 0x1292 / PID 0x0000 | Linux, Windows | 2 |
| NES Adapter | VID 0x1292 / PID 0x0000 | Mac OS X, Windows | 2 |
| NES Controller | VID 0x0F00 / PID 0x0000<br>VID 0x1292 / PID 0x0000 | Windows | 2 |
| NEXiLUX GameCube Adapter | VID 0x0079 / PID 0x0000 | Linux, Windows | 2 |
| NEXT SNES Controller | VID 0x0810 / PID 0x0000<br>VID 0x6167 / PID 0x656D | Android, Linux, Mac OS X, Windows | 4 |
| Nexus | VID 0x0B05 / PID 0x0000 | Windows | 1 |
| NGDS | VID 0x2015 / PID 0x0000 | Windows | 1 |
| Nintendo 3DS | VID 0x057E / PID 0x0000 | Linux | 1 |
| Nintendo GameCube Adapter | VID 0x0079 / PID 0x0000 | Linux | 1 |
| Nintendo Switch | VID 0x11EC / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Nintendo Switch 2 Pro Controller | VID 0x057E / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Nintendo Switch Combined Joy-Cons | VID 0x057E / PID 0x0000<br>VID 0x694E / PID 0x746E | Linux | 3 |
| Nintendo Switch Controller | VID 0x694C / PID 0x2063 | Linux | 1 |
| Nintendo Switch Joy-Con | VID 0x6363 / PID 0x6633 | Android | 1 |
| Nintendo Switch Joy-Con (L) | VID 0x057E / PID 0x0000<br>VID 0x3064 / PID 0x3439<br>VID 0x3461 / PID 0x6235<br>VID 0x6F43 / PID 0x206E | Android, iOS, Linux, Mac OS X, Windows | 10 |
| Nintendo Switch Joy-Con (L/R) | VID 0x057E / PID 0x0000 | iOS | 2 |
| Nintendo Switch Joy-Con (R) | VID 0x057E / PID 0x0000<br>VID 0x3063 / PID 0x3639<br>VID 0x3961 / PID 0x3036<br>VID 0x6539 / PID 0x6465<br>VID 0x6F43 / PID 0x206E | Android, iOS, Linux, Mac OS X, Windows | 11 |
| Nintendo Switch Pro Controller | VID 0x057E / PID 0x0000<br>VID 0x6466 / PID 0x6366<br>VID 0x6539 / PID 0x6434<br>VID 0x6F43 / PID 0x746E | Android, iOS, Linux, Mac OS X, Windows | 15 |
| Nintendo Wii Remote | VID 0x0001 / PID 0x0000 | Linux | 1 |
| Nintendo Wii U Pro Controller | VID 0x057E / PID 0x0000 | Linux | 1 |
| Nokia GC 5000 | VID 0x1D5A / PID 0x0000 | Linux | 1 |
| NSO GameCube Controller | VID 0x057E / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| NSO N64 Controller | VID 0x057E / PID 0x0000<br>VID 0x3135 / PID 0x3266<br>VID 0x6F43 / PID 0x746E | Android, Linux, Mac OS X, Windows | 7 |
| NSO Sega Genesis Controller | VID 0x057E / PID 0x0000 | Linux | 1 |
| NSO SNES Controller | VID 0x057E / PID 0x0000<br>VID 0x4320 / PID 0x6E6F<br>VID 0x6134 / PID 0x6333 | Android, Linux, Mac OS X, Windows | 7 |
| NVIDIA Controller | VID 0x0955 / PID 0x0000<br>VID 0x4149 / PID 0x4320<br>VID 0x6165 / PID 0x3335<br>VID 0x6366 / PID 0x6538 | Android, Linux, Mac OS X, Windows | 12 |
| NVIDIA Shield | VID 0x0955 / PID 0x0000 | Windows | 1 |
| NVIDIA Virtual | VID 0x0955 / PID 0x0000 | Windows | 1 |
| Nyko Airflo EX | VID 0x124B / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Nyko Airflo PS3 Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| Nyko Airflo Xbox Controller | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Nyko CORE | VID 0x1345 / PID 0x0000 | Linux | 1 |
| Nyko Playpad | VID 0x1D79 / PID 0x0000 | Windows | 1 |
| ODROID Go 2 | VID 0x0001 / PID 0x0000 | Linux | 1 |
| Onlive Controller | VID 0x2378 / PID 0x0000 | Windows | 1 |
| Onyx | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Onza CE | VID 0x1689 / PID 0x0000 | Windows | 1 |
| Onza TE | VID 0x1689 / PID 0x0000 | Windows | 1 |
| OPP PS3 Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| Orange Controller | VID 0x146B / PID 0x0000 | Windows | 1 |
| OrangeFox86 DreamPicoPort | VID 0x1209 / PID 0x0000 | Mac OS X, Windows | 2 |
| OUYA Controller | VID 0x2836 / PID 0x0000<br>VID 0x3431 / PID 0x6238<br>VID 0x4720 / PID 0x6D61 | Android, Linux, Windows | 6 |
| P4 Gamepad | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| PC Controller | VID 0x0079 / PID 0x0000<br>VID 0x11FF / PID 0x0000 | Linux, Windows | 2 |
| PDP Afterglow Xbox One Controller | VID 0x0E6F / PID 0x0000 | Linux | 2 |
| PDP Battlefield One | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP Black Camo Xbox Series Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP EA Sports Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP Fightpad Pro GameCube Controller | VID 0x0E6F / PID 0x0000 | Linux, Windows | 2 |
| PDP Kingdom Hearts Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP PS3 Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP PS3 Rock Candy Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP PS3 Versus Fighting | VID 0x0E6F / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| PDP Raven Black Xbox One Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP Realmz Nintendo Switch Controller | VID 0x0E6F / PID 0x0000 | Windows | 1 |
| PDP Rock Candy PS3 Controller | VID 0x726F / PID 0x616D | Android | 1 |
| PDP Xbox 360 Versus Fighting | VID 0x1BAD / PID 0x0000 | Linux | 1 |
| PDP Xbox Atomic | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP Xbox One Controller | VID 0x0E6F / PID 0x0000 | Linux | 2 |
| PDP Xbox Series Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| PDP Xbox Series Kinetic Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Piranha Xtreme PS3 Controller | VID 0x0E8F / PID 0x0000 | Mac OS X | 1 |
| PlaySega | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| PlayStation Adapter | VID 0x0810 / PID 0x0000 | Mac OS X | 1 |
| PlayStation VR2 Sense Controller (L) | VID 0x05AC / PID 0x0000 | iOS | 1 |
| PlayStation VR2 Sense Controller (R) | VID 0x05AC / PID 0x0000 | iOS | 1 |
| Pokken | VID 0x3235 / PID 0x3632 | Android | 1 |
| PowerA | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| PowerA 1428124-01 | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| PowerA Advantage Nintendo Switch 2 Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| PowerA Advantage Xbox Series Controller | VID 0x20D6 / PID 0x0000 | Linux | 1 |
| PowerA Core Controller | VID 0x20D6 / PID 0x0000 | Linux, Windows | 2 |
| PowerA Core Plus Gamecube Controller | VID 0x20D6 / PID 0x0000 | Mac OS X | 1 |
| PowerA Fusion Nintendo Switch Arcade Stick | VID 0x62DD / PID 0x0000 | Linux, Windows | 2 |
| PowerA Fusion Nintendo Switch Fight Pad | VID 0x20D6 / PID 0x0000 | Linux, Windows | 2 |
| PowerA Fusion Pro 2 Controller | VID 0x20D6 / PID 0x0000 | Linux | 1 |
| PowerA Fusion Pro Nintendo Switch Controller | VID 0x62DD / PID 0x0000 | Linux, Windows | 2 |
| PowerA Mini Pro Ex | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| PowerA Nintendo Switch Controller | VID 0x20D6 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| PowerA OPS Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| PowerA OPS Pro Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| PowerA Pro Ex | VID 0x20D6 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| PowerA PS3 Controller | VID 0x0662 / PID 0x0000 | Windows | 1 |
| PowerA Spectra Nintendo Switch Controller | VID 0x20D6 / PID 0x0000 | Linux, Windows | 2 |
| PowerA Xbox One Controller | VID 0x20D6 / PID 0x0000<br>VID 0x24C6 / PID 0x0000 | Linux, Mac OS X | 4 |
| PowerA Xbox One Mini Controller | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| PowerA Xbox One Spectra Infinity | VID 0x20D6 / PID 0x0000 | Linux | 1 |
| PowerA Xbox Series Controller | VID 0x20D6 / PID 0x0000 | Linux | 4 |
| Precision | VID 0x046D / PID 0x0000 | Windows | 1 |
| Precision Controller | VID 0x046D / PID 0x0000 | Linux | 1 |
| Pro Elite PS3 Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| Pro Ex Mini | VID 0x24C6 / PID 0x0000 | Windows | 1 |
| Pro Ex mini PS3 Controller | VID 0x20D6 / PID 0x0000 | Windows | 2 |
| Pro5 | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| PS SS N64 Adapter | VID 0x0925 / PID 0x0000 | Linux | 1 |
| PS1 Controller | VID 0x0810 / PID 0x0000<br>VID 0x0E8F / PID 0x0000 | Windows | 2 |
| PS2 Controller | VID 0x0810 / PID 0x0000<br>VID 0x0925 / PID 0x0000<br>VID 0x0D9D / PID 0x0000<br>VID 0x11FF / PID 0x0000<br>VID 0x146B / PID 0x0000<br>VID 0x3766 / PID 0x3535 | Android, Linux, Windows | 8 |
| PS3 Controller | VID 0x054C / PID 0x0000<br>VID 0x0925 / PID 0x0000<br>VID 0x0A12 / PID 0x0000<br>VID 0x0C12 / PID 0x0000<br>VID 0x0E6F / PID 0x0000<br>VID 0x0E8F / PID 0x0000<br>VID 0x145F / PID 0x0000<br>VID 0x1A34 / PID 0x0000<br>VID 0x1F4F / PID 0x0000<br>VID 0x22BA / PID 0x0000<br>VID 0x2563 / PID 0x0000<br>VID 0x3866 / PID 0x3739<br>VID 0x4C50 / PID 0x5941<br>VID 0x5020 / PID 0x414C<br>VID 0x6132 / PID 0x6264<br>VID 0x6565 / PID 0x6564<br>VID 0x8888 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 37 |
| PS4 Controller | VID 0x054C / PID 0x0000<br>VID 0x0C12 / PID 0x0000<br>VID 0x0E12 / PID 0x0000<br>VID 0x0E16 / PID 0x0000<br>VID 0x11C0 / PID 0x0000<br>VID 0x1E1A / PID 0x0000<br>VID 0x3030 / PID 0x3233<br>VID 0x3366 / PID 0x3430<br>VID 0x3434 / PID 0x6330<br>VID 0x3539 / PID 0x6635<br>VID 0x3638 / PID 0x3362<br>VID 0x3836 / PID 0x3836<br>VID 0x3930 / PID 0x3865<br>VID 0x6233 / PID 0x3435<br>VID 0x6263 / PID 0x6561<br>VID 0x6333 / PID 0x3934<br>VID 0x6365 / PID 0x6364<br>VID 0x6533 / PID 0x6361<br>VID 0x6637 / PID 0x6234 | Android, iOS, Linux, Mac OS X, Windows | 66 |
| PS5 Access Controller | VID 0x054C / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| PS5 Controller | VID 0x054C / PID 0x0000<br>VID 0x3135 / PID 0x3165<br>VID 0x3735 / PID 0x3231<br>VID 0x3764 / PID 0x3734<br>VID 0x6534 / PID 0x6133 | Android, iOS, Linux, Mac OS X, Windows | 23 |
| PSX | VID 0x0583 / PID 0x0000 | Windows | 1 |
| PXN P30 Pro Mobile | VID 0x045E / PID 0x0000 | Mac OS X | 1 |
| Qanba 2 | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Qanba 2P | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Qanba 4RAF | VID 0x3939 / PID 0x6233 | Android | 1 |
| Qanba Arcade Joystick | VID 0x0F30 / PID 0x0000 | Linux | 1 |
| Qanba Arcade Stick 1008 | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Qanba Arcade Stick 4018 | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Qanba Dragon Arcade Joystick | VID 0x2C22 / PID 0x0000 | Windows | 1 |
| Qanba Dragon Arcade Joystick PS3 Controller | VID 0x2C22 / PID 0x0000 | Linux, Mac OS X | 2 |
| Qanba Dragon Arcade Joystick PS4 Controller | VID 0x2C22 / PID 0x0000 | Linux | 1 |
| Qanba Drone 2 Arcade Joystick PS4 Controller | VID 0x2C22 / PID 0x0000 | Linux | 1 |
| Qanba Drone 2 Arcade Joystick PS5 Controller | VID 0x2C22 / PID 0x0000 | Linux | 1 |
| Qanba Drone Arcade PS4 Joystick | VID 0x2C22 / PID 0x0000 | Linux | 1 |
| Qanba Drone Arcade Stick | VID 0x2C22 / PID 0x0000 | Mac OS X, Windows | 2 |
| Qanba Joystick | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Qanba Joystick Plus | VID 0x0F30 / PID 0x0000 | Linux, Windows | 2 |
| Qanba Joystick Q4RAF | VID 0x1A34 / PID 0x0000 | Windows | 1 |
| Qanba Obsidian Arcade Joystick PS3 Controller | VID 0x2C22 / PID 0x0000 | Linux | 1 |
| Qanba Obsidian Arcade Joystick PS4 Controller | VID 0x2C22 / PID 0x0000 | Linux | 1 |
| Qanba Obsidian Arcade Stick PS3 Controller | VID 0x2C22 / PID 0x0000 | Windows | 1 |
| Qanba Obsidian Arcade Stick PS4 Controller | VID 0x2C22 / PID 0x0000 | Windows | 1 |
| R1 Mobile Controller | VID 0x248A / PID 0x0000 | Windows | 1 |
| RadioShack | VID 0x6708 / PID 0x0000 | Windows | 1 |
| Ramox FPS Controller | VID 0x11FF / PID 0x0000 | Windows | 1 |
| Raphnet 3DO Adapter | VID 0x289B / PID 0x0000 | Windows | 2 |
| Raphnet 4nes4snes | VID 0x289B / PID 0x0000 | Linux | 1 |
| Raphnet Dreamcast Adapter | VID 0x289B / PID 0x0000 | Windows | 2 |
| Raphnet Dual NES Adapter | VID 0x289B / PID 0x0000 | Linux | 1 |
| Raphnet GameCube Adapter | VID 0x289B / PID 0x0000 | Linux, Windows | 3 |
| Raphnet GC and N64 Adapter | VID 0x1740 / PID 0x0000<br>VID 0x289B / PID 0x0000 | Linux, Windows | 5 |
| Raphnet Jaguar Adapter | VID 0x289B / PID 0x0000 | Windows | 1 |
| Raphnet N64 Adapter | VID 0x289B / PID 0x0000 | Linux, Windows | 8 |
| Raphnet NES Adapter | VID 0x289B / PID 0x0000 | Windows | 1 |
| Raphnet PlayStation Adapter | VID 0x289B / PID 0x0000 | Windows | 1 |
| Raphnet Saturn | VID 0x289B / PID 0x0000 | Windows | 1 |
| Raphnet Saturn Adapter 2.0 | VID 0x289B / PID 0x0000 | Windows | 1 |
| Raphnet SNES Adapter | VID 0x289B / PID 0x0000 | Mac OS X, Windows | 7 |
| Raphnet Vectrex Adapter | VID 0x289B / PID 0x0000 | Windows | 1 |
| Raphnet Wii Classic Adapter | VID 0x289B / PID 0x0000 | Linux, Mac OS X, Windows | 5 |
| Raphnet Wii Classic Adapter V3 | VID 0x289B / PID 0x0000 | Linux | 1 |
| Rapoo Gamepad | VID 0x0079 / PID 0x0000 | Windows | 1 |
| Razer Huntsman V3 Pro | VID 0x1532 / PID 0x0000 | Windows | 1 |
| Razer Hydra | VID 0x1532 / PID 0x0000 | Windows | 1 |
| Razer Junglecat | VID 0x3835 / PID 0x6661 | Android | 1 |
| Razer Kishi | VID 0x27F8 / PID 0x0000<br>VID 0x3364 / PID 0x6633 | Android, Linux, Windows | 4 |
| Razer Onza Classic Edition | VID 0x1689 / PID 0x0000 | Linux | 1 |
| Razer Onza TE | VID 0x1689 / PID 0x0000 | Mac OS X | 1 |
| Razer Panthera PS3 Controller | VID 0x1532 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Razer Panthera PS4 Controller | VID 0x1532 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Razer Panthera PS4 Evo Arcade Stick | VID 0x1532 / PID 0x0000 | Linux | 1 |
| Razer Raiju | VID 0x1532 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Razer Raiju Mobile | VID 0x1532 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 6 |
| Razer Raiju TE | VID 0x1532 / PID 0x0000 | Windows | 2 |
| Razer Raiju Tournament Edition | VID 0x1532 / PID 0x0000 | Linux | 1 |
| Razer Raiju UE | VID 0x1532 / PID 0x0000 | Windows | 2 |
| Razer Raion PS4 Fightpad | VID 0x1532 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Razer Sabertooth | VID 0x1689 / PID 0x0000<br>VID 0x24C6 / PID 0x0000 | Linux | 3 |
| Razer Serval | VID 0x1532 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 6 |
| Razer Wildcat | VID 0x1532 / PID 0x0000 | Linux, Mac OS X | 2 |
| Razer Wolverine PS5 Controller | VID 0x1532 / PID 0x0000 | Linux | 1 |
| Razer Wolverine Ultimate Xbox Controller | VID 0x1532 / PID 0x0000 | Linux | 1 |
| Razer Wolverine V2 Xbox Controller | VID 0x1532 / PID 0x0000 | Linux | 1 |
| Redgear | VID 0x2563 / PID 0x0000 | Mac OS X | 1 |
| Redragon Saturn | VID 0x2563 / PID 0x0000 | Mac OS X | 1 |
| Remote | VID 0x05AC / PID 0x0000 | iOS | 2 |
| Retro Bit Legacy16 | VID 0x0F0D / PID 0x0000 | Linux | 1 |
| Retro Bit Saturn Controller | VID 0x2075 / PID 0x6552 | Android | 1 |
| Retro Bit Sega Genesis Adapter | VID 0x1292 / PID 0x0000 | Mac OS X, Windows | 2 |
| Retro Bit SNES Controller | VID 0x2073 / PID 0x3131<br>VID 0x6530 / PID 0x3239 | Android | 2 |
| Retro Controller | VID 0x0079 / PID 0x0000<br>VID 0x0583 / PID 0x0000<br>VID 0x3735 / PID 0x3664<br>VID 0x466F / PID 0x616C | Android, Linux, Mac OS X, Windows | 8 |
| Retro Fighters D6 | VID 0x0079 / PID 0x0000<br>VID 0x2563 / PID 0x0000 | Linux, Windows | 4 |
| Retrode Adapter | VID 0x0403 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| RetroFighters Brawler64 Pro | VID 0x0E60 / PID 0x0000<br>VID 0x2560 / PID 0x0000 | Linux, Windows | 4 |
| RetroGame Joypad | VID 0x484B / PID 0x0000 | Linux | 1 |
| Retroid Pocket | VID 0x2078 / PID 0x6F43<br>VID 0x6661 / PID 0x6165<br>VID 0x696F / PID 0x2064 | Android | 3 |
| Retroid Pocket 2 | VID 0x3337 / PID 0x6165 | Android | 1 |
| Retrolink | VID 0x6633 / PID 0x3633 | Android | 1 |
| Retrolink Sega Saturn Classic Controller | VID 0x12BD / PID 0x0000 | Windows | 1 |
| Retrolink SNES Controller | VID 0x0079 / PID 0x0000<br>VID 0x12BD / PID 0x0000 | Mac OS X, Windows | 2 |
| Retronic Adapter | VID 0x1781 / PID 0x0000 | Linux | 1 |
| RetroPad | VID 0xF000 / PID 0x0000 | Linux | 1 |
| RetroStone 2 Controller | VID 0x6552 / PID 0x7274 | Linux | 1 |
| RetroUSB N64 RetroPort | VID 0x1234 / PID 0x0000<br>VID 0x3537 / PID 0x6333<br>VID 0x6569 / PID 0x6F43 | Android, Linux, Mac OS X, Windows | 5 |
| RetroUSB RetroPad | VID 0xF000 / PID 0x0000 | Windows | 1 |
| RetroUSB SNES RetroPort | VID 0x3063 / PID 0x3838<br>VID 0x556F / PID 0x4253 | Android | 2 |
| RetroUSB Super RetroPort | VID 0xF000 / PID 0x0000 | Windows | 1 |
| Revenger | VID 0x0583 / PID 0x0000 | Windows | 1 |
| Revolution Pro Controller | VID 0x146B / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Revolution Pro Controller 2 | VID 0x146B / PID 0x0000 | Windows | 1 |
| Revolution Pro Controller 3 | VID 0x146B / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Rii RK707 | VID 0x054C / PID 0x0000 | Mac OS X | 1 |
| Rock Candy | VID 0x0E6F / PID 0x0000 | Linux, Windows | 3 |
| Rock Candy Controller | VID 0x24C6 / PID 0x0000 | Windows | 1 |
| Rock Candy Nintendo Switch Controller | VID 0x0E6F / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Rock Candy PS3 Controller | VID 0x0E6F / PID 0x0000<br>VID 0x24C6 / PID 0x0000 | Linux, Mac OS X, Windows | 5 |
| Rock Candy Switch Controller | VID 0x6534 / PID 0x6433 | Android | 1 |
| Rock Candy Xbox 360 Controller | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| Rock Candy Xbox One Controller | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Rockfire CosmoVoyager | VID 0x0583 / PID 0x0000 | Windows | 1 |
| Rockfire MaxFire G08XU | VID 0x0583 / PID 0x0000 | Linux, Windows | 2 |
| Rockfire PlayStation Bridge | VID 0x0583 / PID 0x0000 | Linux | 1 |
| Rockfire Space Ranger | VID 0x0583 / PID 0x0000 | Windows | 1 |
| ROG Chakram | VID 0x0B05 / PID 0x0000 | Windows | 2 |
| ROG Chakram Core | VID 0x0B05 / PID 0x0000 | Windows | 1 |
| ROG Chakram X | VID 0x0B05 / PID 0x0000 | Windows | 3 |
| Rumble Force | VID 0x044F / PID 0x0000 | Windows | 1 |
| RX Gamepad | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Sabertooth | VID 0x1689 / PID 0x0000<br>VID 0x24C6 / PID 0x0000 | Windows | 2 |
| Saffun Controller | VID 0x0E6F / PID 0x0000 | Linux, Windows | 2 |
| Saitek Cyborg | VID 0x06A3 / PID 0x0000 | Windows | 2 |
| Saitek Cyborg PlayStation Controller | VID 0x06A3 / PID 0x0000 | Linux | 1 |
| Saitek Cyborg Rumble Pad | VID 0x06A3 / PID 0x0000 | Mac OS X | 1 |
| Saitek Dual Analog | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Saitek P150 | VID 0x06A3 / PID 0x0000 | Linux | 1 |
| Saitek P220 | VID 0x06A3 / PID 0x0000 | Linux, Windows | 2 |
| Saitek P2500 Force Rumble | VID 0x06A3 / PID 0x0000 | Linux, Windows | 2 |
| Saitek P2600 | VID 0x06A3 / PID 0x0000 | Linux, Windows | 3 |
| Saitek P2900 | VID 0x06A3 / PID 0x0000 | Linux, Windows | 2 |
| Saitek P3200 | VID 0x06A3 / PID 0x0000 | Windows | 1 |
| Saitek P3200 Rumble | VID 0x06A3 / PID 0x0000 | Linux | 1 |
| Saitek P380 | VID 0x0F30 / PID 0x0000 | Linux | 1 |
| Saitek P480 Rumble | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Saitek P880 | VID 0x06A3 / PID 0x0000 | Linux, Windows | 2 |
| Saitek P990 | VID 0x06A3 / PID 0x0000 | Windows | 1 |
| Saitek P990 Dual Analog | VID 0x06A3 / PID 0x0000 | Linux | 1 |
| Saitek PS1000 PlayStation Controller | VID 0x06A3 / PID 0x0000 | Windows | 1 |
| Saitek PS2700 PlayStation Controller | VID 0x06A3 / PID 0x0000 | Windows | 1 |
| Saitek PS2700 Rumble | VID 0x06A3 / PID 0x0000 | Linux | 1 |
| Saitek Rumble | VID 0x0F30 / PID 0x0000 | Windows | 1 |
| Samsung EIGP20 | VID 0x04E8 / PID 0x0000<br>VID 0x3430 / PID 0x3335<br>VID 0x6E75 / PID 0x2067 | Android, Linux, Mac OS X, Windows | 5 |
| Sanwa 4Button | VID 0x12BD / PID 0x0000 | Windows | 1 |
| Sanwa Easy Grip | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Sanwa Micro Grip P3 | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Sanwa Micro Grip Pro | VID 0x11C0 / PID 0x0000<br>VID 0x1241 / PID 0x0000 | Windows | 2 |
| Sanwa Online Grip | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Sanwa PlayOnline Mobile | VID 0x0773 / PID 0x0000<br>VID 0x6239 / PID 0x3638 | Android, Mac OS X, Windows | 3 |
| Sanwa PlayStation Adapter | VID 0x0D9D / PID 0x0000 | Windows | 1 |
| Sanwa Smart Grip II | VID 0x0583 / PID 0x0000 | Windows | 1 |
| Sanwa Virtua Grip | VID 0x0663 / PID 0x0000 | Windows | 1 |
| Satechi Controller | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Saturn | VID 0x6233 / PID 0x3762<br>VID 0x6331 / PID 0x3833<br>VID 0x6539 / PID 0x3530 | Android | 3 |
| Savior | VID 0x1DD8 / PID 0x0000 | Linux | 1 |
| Score A | VID 0x044F / PID 0x0000 | Windows | 1 |
| Scuf Envision | VID 0x2E95 / PID 0x0000 | Linux | 3 |
| Scuf PS4 Controller | VID 0x2E95 / PID 0x0000 | Windows | 1 |
| Sega Genesis Mini 3B Controller | VID 0x0CA3 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Sega Mega Drive Mini 6B Controller | VID 0x0CA3 / PID 0x0000 | Windows | 1 |
| Sega Multi Controller | VID 0x04D8 / PID 0x0000 | Windows | 1 |
| Sega Saturn | VID 0x0079 / PID 0x0000<br>VID 0x04B4 / PID 0x0000<br>VID 0x1781 / PID 0x0000 | Linux, Mac OS X | 4 |
| Sega Saturn Adapter | VID 0x0500 / PID 0x0000 | Windows | 1 |
| Sega Saturn Controller | VID 0x04B4 / PID 0x0000<br>VID 0x0773 / PID 0x0000<br>VID 0xF000 / PID 0x0000 | Windows | 3 |
| SFC30 Joystick | VID 0x1235 / PID 0x0000 | Mac OS X | 1 |
| SFX | VID 0x073B / PID 0x0000 | Windows | 1 |
| SG H510 | VID 0x3333 / PID 0x6138<br>VID 0x3339 / PID 0x3563<br>VID 0x6536 / PID 0x6536 | Android | 3 |
| ShanWan Gamepad | VID 0x20BC / PID 0x0000<br>VID 0x2563 / PID 0x0000 | Linux, Mac OS X, Windows | 8 |
| Shogun Bros Chameleon X1 | VID 0x21F8 / PID 0x0000 | Windows | 1 |
| SL6566 | VID 0x1A34 / PID 0x0000 | Linux | 1 |
| SmartJoy PlayStation Adapter | VID 0x0925 / PID 0x0000 | Linux | 1 |
| SN30 PP | VID 0x6363 / PID 0x3966 | Android | 1 |
| SnakeByte 4S PS4 Controller | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Snakebyte Xbox Series Controller | VID 0x294B / PID 0x0000 | Linux | 1 |
| SNES | VID 0x6666 / PID 0x6361 | Android | 1 |
| SNES Adapter | VID 0x5355 / PID 0x2042 | Android | 1 |
| SNES Controller | VID 0x0079 / PID 0x0000<br>VID 0x0314 / PID 0x0000<br>VID 0x1292 / PID 0x0000<br>VID 0x1781 / PID 0x0000<br>VID 0x288B / PID 0x0000<br>VID 0x6147 / PID 0x656D | Android, Linux, Windows | 7 |
| SNES RetroPort | VID 0xF000 / PID 0x0000 | Mac OS X | 1 |
| Sony DualShock 2 | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| Sony DualShock 3 | VID 0x7331 / PID 0x0000 | Windows | 1 |
| Sony DualShock 4 | VID 0x054C / PID 0x0000 | Linux | 1 |
| Sony DualShock 4 Adapter | VID 0x054C / PID 0x0000 | Mac OS X | 1 |
| Sony DualShock 4 V2 | VID 0x054C / PID 0x0000 | Mac OS X | 1 |
| Sony PlayStation Adapter | VID 0x04D9 / PID 0x0000<br>VID 0x05E3 / PID 0x0000<br>VID 0x14FE / PID 0x0000<br>VID 0x6666 / PID 0x0000 | Linux, Mac OS X, Windows | 7 |
| Sony PlayStation Classic Controller | VID 0x054C / PID 0x0000<br>VID 0x6232 / PID 0x3061 | Android, Linux, Mac OS X, Windows | 4 |
| Sony PlayStation Controller | VID 0x2563 / PID 0x0000<br>VID 0x25F0 / PID 0x0000<br>VID 0x4920 / PID 0x746E<br>VID 0x656C / PID 0x7373 | Android, Windows | 4 |
| Sony PlayStation Portable | VID 0x00FF / PID 0x0000 | Linux, Windows | 2 |
| Sony PlayStation Vita | VID 0x054C / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Sony PSP | VID 0x3430 / PID 0x3662 | Android | 1 |
| Sony Vita | VID 0x3464 / PID 0x3462 | Android | 1 |
| Speedlink 6555 | VID 0x1A34 / PID 0x0000 | Windows | 1 |
| Speedlink 6566 | VID 0x1A34 / PID 0x0000 | Windows | 1 |
| Speedlink Competition Pro | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Speedlink Strike FX | VID 0x0E8F / PID 0x0000 | Windows | 1 |
| Speedlink Torid | VID 0x045E / PID 0x0000<br>VID 0x11C0 / PID 0x0000 | Linux, Windows | 2 |
| SpeedLink Xeox Pro Analog | VID 0x045E / PID 0x0000 | Linux | 1 |
| Steam Virtual Gamepad | VID 0x045E / PID 0x0000<br>VID 0x28DE / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Steel Play Metaltech PS4 Controller | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| SteelSeries | VID 0x0111 / PID 0x0000 | Windows | 1 |
| SteelSeries Free | VID 0x1038 / PID 0x0000 | Linux, Windows | 2 |
| SteelSeries Nimbus | VID 0x0111 / PID 0x0000<br>VID 0x1038 / PID 0x0000 | Android, Mac OS X | 4 |
| SteelSeries Nimbus Cloud | VID 0x1038 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| SteelSeries Nimbus Plus | VID 0x4948 / PID 0x2044<br>VID 0x6439 / PID 0x3737<br>VID 0x694E / PID 0x626D | Android, Linux, Mac OS X | 4 |
| SteelSeries Stratus Duo | VID 0x0111 / PID 0x0000<br>VID 0x1038 / PID 0x0000 | Linux, Mac OS X, Windows | 8 |
| SteelSeries Stratus XL | VID 0x0111 / PID 0x0000<br>VID 0x1038 / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Street Fighter Fightstick TE | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Street Fighter IV Fightstick TE | VID 0x1BAD / PID 0x0000 | Linux | 1 |
| Suncom SFX Plus | VID 0x073B / PID 0x0000 | Linux | 1 |
| Super Famicom Controller | VID 0x0079 / PID 0x0000<br>VID 0x081F / PID 0x0000 | Linux, Windows | 3 |
| Super Joy Box 5 Pro | VID 0x6666 / PID 0x0000 | Linux | 1 |
| Super Racer | VID 0x1234 / PID 0x0000 | Windows | 1 |
| Super RetroPort | VID 0xF000 / PID 0x0000 | Linux | 1 |
| SZMY Power 3 Turbo | VID 0x0E8F / PID 0x0000 | Linux | 1 |
| SZMY Power DS4 Controller | VID 0x7545 / PID 0x0000 | Linux | 1 |
| SZMY Power Gamepad | VID 0x7545 / PID 0x0000 | Linux | 1 |
| Szmy Power PC Gamepad | VID 0x7545 / PID 0x0000 | Mac OS X, Windows | 2 |
| SZMY Power PS3 Controller | VID 0x0E8F / PID 0x0000 | Linux | 1 |
| T16000M | VID 0x044F / PID 0x0000 | Windows | 1 |
| TAC GEAR | VID 0x0F0D / PID 0x0000 | Windows | 1 |
| Taito Egret II Mini Control Panel | VID 0x0AE4 / PID 0x0000<br>VID 0x3537 / PID 0x6136 | Android, Linux, Mac OS X, Windows | 4 |
| Taito Egret II Mini Controller | VID 0x0AE4 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| TE Kitty | VID 0x14D8 / PID 0x0000 | Windows | 1 |
| Team 5 | VID 0x19FA / PID 0x0000 | Windows | 1 |
| Techmobility X6-38V | VID 0x07B5 / PID 0x0000 | Windows | 1 |
| Technology Innovation PlayStation Adapter | VID 0x22BA / PID 0x0000 | Linux | 1 |
| Technology Innovation PS2 Adapter | VID 0x22BA / PID 0x0000 | Windows | 1 |
| Technosaurus Magic Gamepad | VID 0x00E0 / PID 0x0000 | Windows | 1 |
| Tencent Xianyou Gamepad | VID 0x11C6 / PID 0x0000 | Windows | 1 |
| TGZ Controller | VID 0x0079 / PID 0x0000<br>VID 0x3535 / PID 0x3832<br>VID 0x6F43 / PID 0x746E | Android, Linux, Mac OS X, Windows | 6 |
| THEC64 Joystick | VID 0x1C59 / PID 0x0000<br>VID 0x3763 / PID 0x6663 | Android, Linux, Mac OS X, Windows | 4 |
| THEGamepad | VID 0x1C59 / PID 0x0000<br>VID 0x6232 / PID 0x3432 | Android, Linux, Mac OS X, Windows | 4 |
| Thrustmaster Dual Analog 3.2 | VID 0x044F / PID 0x0000 | Linux, Mac OS X | 2 |
| Thrustmaster Dual Analog 4 | VID 0x044F / PID 0x0000 | Linux, Windows | 2 |
| Thrustmaster Dual Trigger | VID 0x044F / PID 0x0000 | Linux | 1 |
| Thrustmaster Dual Trigger PlayStation Controller | VID 0x044F / PID 0x0000 | Linux, Windows | 2 |
| Thrustmaster eSwap Pro Controller | VID 0x044F / PID 0x0000 | Android, Linux, Mac OS X, Windows | 4 |
| Thrustmaster FGT Rumble | VID 0x044F / PID 0x0000 | Linux | 1 |
| Thrustmaster Firestorm Digital 2 | VID 0x07B5 / PID 0x0000 | Linux | 1 |
| Thrustmaster Firestorm Dual Analog 2 | VID 0x044F / PID 0x0000 | Linux | 1 |
| Thrustmaster Firestorm Dual Power | VID 0x044F / PID 0x0000 | Linux, Mac OS X, Windows | 5 |
| Thrustmaster GP XID | VID 0x044F / PID 0x0000 | Linux | 1 |
| Thrustmaster GPX | VID 0x24C6 / PID 0x0000 | Linux | 1 |
| Thrustmaster Run N Drive PlayStation Controller | VID 0x044F / PID 0x0000 | Linux, Windows | 5 |
| Thrustmaster T Mini | VID 0x044F / PID 0x0000 | Linux | 1 |
| Thrustmaster Vibrating Gamepad | VID 0x044F / PID 0x0000 | Linux | 1 |
| ThundeRobot G30 | VID 0x1001 / PID 0x0000 | Windows | 1 |
| Thunderpad | VID 0x046D / PID 0x0000 | Windows | 1 |
| TigerGame PlayStation Adapter | VID 0x6666 / PID 0x0000 | Windows | 2 |
| TMini | VID 0x044F / PID 0x0000 | Windows | 1 |
| Tomee NES Adapter | VID 0x1D57 / PID 0x0000 | Mac OS X, Windows | 2 |
| Tomee Retro Controller | VID 0x12BD / PID 0x0000 | Mac OS X | 1 |
| Tomee SNES Adapter | VID 0x1D57 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| Tomee SNES Controller | VID 0x12BD / PID 0x0000 | Linux, Mac OS X | 2 |
| Toodles 2008 Chimp PC PS3 Controller | VID 0x14D8 / PID 0x0000 | Linux | 1 |
| Torid | VID 0x045E / PID 0x0000<br>VID 0x11C0 / PID 0x0000 | Linux | 2 |
| Tournament PS3 Controller | VID 0x20D6 / PID 0x0000 | Windows | 1 |
| TRBot Virtual Joypad | VID 0x0378 / PID 0x0000<br>VID 0x06F0 / PID 0x0000<br>VID 0x0A68 / PID 0x0000<br>VID 0x0DE0 / PID 0x0000 | Linux | 4 |
| Tronsmart | VID 0x11C0 / PID 0x0000 | Windows | 1 |
| Trust 850F | VID 0x06D6 / PID 0x0000 | Windows | 1 |
| Trust Gamepad | VID 0x05B8 / PID 0x0000<br>VID 0x145F / PID 0x0000 | Linux, Mac OS X, Windows | 4 |
| Trust Predator GM1200 | VID 0x145F / PID 0x0000 | Windows | 1 |
| Trust Sight Fighter | VID 0x0458 / PID 0x0000 | Windows | 1 |
| Turtle Beach ReactR | VID 0x10F5 / PID 0x0000 | Linux | 2 |
| Turtle Beach Recon | VID 0x10F5 / PID 0x0000 | Linux | 1 |
| Turtle Beach Rematch Nintendo Switch Controller | VID 0x10F5 / PID 0x0000 | Linux | 1 |
| TWCS Throttle | VID 0x044F / PID 0x0000 | Windows | 1 |
| Twin Joystick | VID 0x5520 / PID 0x4253 | Android | 1 |
| Twin PlayStation Adapter | VID 0x0810 / PID 0x0000 | Linux | 1 |
| Twin Shock | VID 0x1241 / PID 0x0000 | Windows | 1 |
| Twin USB Joystick | VID 0x0810 / PID 0x0000 | Mac OS X | 1 |
| TwinShock PS2 Controller | VID 0x04D9 / PID 0x0000 | Windows | 1 |
| Uberwith Controller | VID 0x2563 / PID 0x0000 | Mac OS X | 1 |
| Ultimate Atari Fight Stick | VID 0x16C0 / PID 0x0000 | Linux, Mac OS X | 2 |
| Unico MVS Mini Pad | VID 0x0E6F / PID 0x0000 | Linux | 1 |
| Uniplay U6 | VID 0x1915 / PID 0x0000 | Linux, Mac OS X, Windows | 3 |
| uRage Gamepad | VID 0x1C10 / PID 0x0000 | Windows | 1 |
| USB Controller | VID 0x0079 / PID 0x0000<br>VID 0x040B / PID 0x0000<br>VID 0x04B4 / PID 0x0000<br>VID 0x07B5 / PID 0x0000<br>VID 0x0F30 / PID 0x0000<br>VID 0x11FF / PID 0x0000<br>VID 0x12BD / PID 0x0000<br>VID 0x146B / PID 0x0000<br>VID 0x1A34 / PID 0x0000<br>VID 0x2F24 / PID 0x0000<br>VID 0x6666 / PID 0x0000 | Windows | 11 |
| USB Gamepad | VID 0x0079 / PID 0x0000<br>VID 0x0810 / PID 0x0000 | Linux | 3 |
| USB Vibration Joystick | VID 0x2563 / PID 0x0000 | Windows | 1 |
| V5 Game Pad | VID 0x2888 / PID 0x0000 | Windows | 1 |
| Valve Steam Controller | VID 0x28DE / PID 0x0000<br>VID 0x3034 / PID 0x6439<br>VID 0x6466 / PID 0x3832 | Android, iOS, Linux | 16 |
| Valve Steam Deck | VID 0x28DE / PID 0x0000 | Linux | 2 |
| Venom PS4 Arcade Joystick | VID 0x0079 / PID 0x0000 | Linux, Windows | 4 |
| Victrix Pro PS4 Fightstick | VID 0x0E6F / PID 0x0000 | Linux | 2 |
| Victrix PS4 Pro Fightstick | VID 0x0E6F / PID 0x0000 | Mac OS X, Windows | 4 |
| Vivo GP2031 | VID 0x0704 / PID 0x0000 | Linux | 1 |
| vJoy Device | VID 0x1234 / PID 0x0000 | Windows | 1 |
| Void Genesis | VID 0x38D2 / PID 0x0000 | Windows | 2 |
| VR Box Controller | VID 0x05AC / PID 0x0000 | Linux | 1 |
| VX Gaming Command Series | VID 0x4F43 / PID 0x4D4D | Linux | 1 |
| Warrior Joypad JS083 | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Wii Classic Adapter | VID 0x3531 / PID 0x3064<br>VID 0x6364 / PID 0x3436 | Android | 2 |
| Wii Remote | VID 0x6957 / PID 0x6D69 | Mac OS X | 1 |
| Wii U Pro | VID 0x057E / PID 0x0000 | Windows | 1 |
| Wii U Pro Controller | VID 0x6957 / PID 0x6D69 | Mac OS X | 1 |
| Wildcat | VID 0x1532 / PID 0x0000 | Windows | 1 |
| Wolverine | VID 0x1532 / PID 0x0000 | Windows | 1 |
| Xbox 360 Controller | VID 0x045E / PID 0x0000<br>VID 0x0738 / PID 0x0000<br>VID 0x0E6F / PID 0x0000<br>VID 0x162E / PID 0x0000<br>VID 0x1BAD / PID 0x0000<br>VID 0x24C6 / PID 0x0000<br>VID 0x3139 / PID 0x3462<br>VID 0x3320 / PID 0x3036<br>VID 0x3732 / PID 0x3830<br>VID 0x6258 / PID 0x786F<br>VID 0x6638 / PID 0x3462<br>VID 0x6638 / PID 0x3733 | Android, Linux, Mac OS X, Windows | 40 |
| Xbox 360 Fightpad | VID 0x0738 / PID 0x0000 | Windows | 1 |
| Xbox 360 Receiver | VID 0x045E / PID 0x0000 | Linux, Windows | 2 |
| Xbox Adaptive Controller | VID 0x045E / PID 0x0000 | Mac OS X, Windows | 2 |
| Xbox Controller | VID 0x045E / PID 0x0000<br>VID 0x062A / PID 0x0000<br>VID 0x0738 / PID 0x0000<br>VID 0x0C12 / PID 0x0000<br>VID 0x0E6F / PID 0x0000<br>VID 0x3931 / PID 0x6565<br>VID 0x6258 / PID 0x786F<br>VID 0x6972 / PID 0x2063<br>VID 0x736F / PID 0x666F<br>VID 0xFFFF / PID 0x0000 | Android, Linux, Windows | 18 |
| Xbox Elite Controller | VID 0x045E / PID 0x0000 | iOS | 2 |
| Xbox Elite Controller Series 2 | VID 0x045E / PID 0x0000 | Mac OS X | 1 |
| Xbox One Controller | VID 0x045E / PID 0x0000<br>VID 0x0E6F / PID 0x0000<br>VID 0x24C6 / PID 0x0000<br>VID 0x3232 / PID 0x3366<br>VID 0x3237 / PID 0x3864<br>VID 0x3363 / PID 0x6166<br>VID 0x3364 / PID 0x3361<br>VID 0x5720 / PID 0x7269<br>VID 0x6231 / PID 0x3765 | Android, iOS, Linux, Mac OS X, Windows | 58 |
| Xbox One Elite | VID 0x045E / PID 0x0000 | Linux | 1 |
| Xbox One Elite 2 Controller | VID 0x045E / PID 0x0000 | Android, Linux, Mac OS X | 5 |
| Xbox One Elite Series 2 | VID 0x045E / PID 0x0000 | Linux | 1 |
| Xbox Series Controller | VID 0x045E / PID 0x0000<br>VID 0x3836 / PID 0x3532 | Android, iOS, Linux, Mac OS X, Windows | 43 |
| Xeox | VID 0x1A34 / PID 0x0000 | Windows | 1 |
| XEOX SL6556 BK | VID 0x0C45 / PID 0x0000 | Linux | 1 |
| Xeox SL6556BK | VID 0x0C45 / PID 0x0000 | Windows | 1 |
| XGear | VID 0x0E6F / PID 0x0000 | Windows | 1 |
| Xiaomi Black Shark (L) | VID 0xFFE0 / PID 0x0000 | Windows | 1 |
| Xiaomi Controller | VID 0x2717 / PID 0x0000 | Android, Linux, Mac OS X, Windows | 4 |
| Xiaomi XMGP01YM | VID 0x20BC / PID 0x0000<br>VID 0x2717 / PID 0x0000 | Windows | 2 |
| XinMo Dual Arcade | VID 0x16C0 / PID 0x0000 | Linux, Windows | 2 |
| XInput Adapter | VID 0x045E / PID 0x0000 | Linux | 1 |
| Xterminator Digital Gamepad | VID 0x047D / PID 0x0000 | Windows | 1 |
| Yawman Arrow | VID 0x362C / PID 0x0000 | Windows | 1 |
| ZDT Android Controller | VID 0x0079 / PID 0x0000 | Windows | 1 |
| Zenaim Arcade Controller | VID 0x3507 / PID 0x0000 | Windows | 1 |
| Zeroplus Adapter | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Zeroplus P4 | VID 0x0C12 / PID 0x0000 | Linux, Mac OS X | 4 |
| Zeroplus P4 Gamepad | VID 0x0C12 / PID 0x0000 | Windows | 1 |
| Zeroplus PS4 Controller | VID 0x0C12 / PID 0x0000 | Linux | 1 |
| ZhiXu GuliKit D | VID 0x0079 / PID 0x0000 | Linux | 1 |
