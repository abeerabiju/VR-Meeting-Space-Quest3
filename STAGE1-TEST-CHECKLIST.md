# Stage 1 test checklist: join a meeting on the same Wi-Fi

Branch: `stage1-join` (written 2026-12-16, **not tested yet**)
`main` stays as it is until this branch has passed these tests.

## What Stage 1 does

| Who | What happens |
|---|---|
| Host | Taps **Start Meeting** on the tablet. The meeting is announced on the Wi-Fi. The host is placed at the head of the table. |
| Guest | Taps **Join Meeting**. The headset searches the Wi-Fi for up to 20 s, finds the meeting and asks to join. |
| Host | Sees "Guest-1234 wants to join". Taps **Accept** (green) or **Decline** (red). The guest has 60 s to get an answer. |
| Guest | If accepted, joins and is placed at a side seat. If declined, sees "The host declined your request to join." |
| Host | **Remove Guest** (red, press twice): the guest sees "You were removed from the meeting by the host." |
| Host | **Lock Room** (blue): new join requests are refused with "The meeting is locked by the host." |
| Host | **End Meeting** (green, press twice): every guest sees "The host ended the meeting." |
| Guest | **Leave Meeting** (red, press twice). If the host's headset quits or loses Wi-Fi, guests see "Connection to the host was lost — the meeting has ended." |

Tablet buttons by state:

| State | Green | Blue | Red |
|---|---|---|---|
| Not in a meeting | Start Meeting | Join Meeting | - |
| Searching / waiting | - | - | Cancel |
| Host | End Meeting | Lock / Unlock Room | Remove Guest |
| Host, someone asking to join | Accept | Lock / Unlock Room | Decline |
| Guest | - | - | Leave Meeting |

No Meta account data is used. Names are made locally ("Guest-1234").

## Before you test

1. Use a **phone hotspot** (or a private router), not the university Wi-Fi. University networks often block devices from talking to each other ("client isolation"), and then nothing will be found.
2. Put both devices on that hotspot. If you test with the PC, turn the Windows network to **Private** and allow Unity through the **Windows Firewall** when Windows asks.
3. Get the branch: `git fetch` then `git checkout stage1-join`, or download the branch ZIP from GitHub (choose the `stage1-join` branch first).

## Ways to test (easiest first)

| Setup | Host | Guest |
|---|---|---|
| A. One PC only | Unity Editor | Unity **Multiplayer Play Mode** virtual player (Window > Multiplayer Play Mode), if installed. Without it, only test the host steps alone (Start → Lock → End). |
| B. PC + 1 headset | Unity Editor (Play, with or without Link) | Quest 3 running the built APK |
| C. 2 headsets | Quest 3 APK | Quest 3 APK |

## Steps and what to write down

| # | Step | Expected | Result |
|---|---|---|---|
| 1 | Open the project on the `stage1-join` branch | No red compile errors | |
| 2 | Host: Start Meeting | Tablet: "HOST - meeting open"; you are at the head of the table | |
| 3 | Guest: Join Meeting | "Looking for a meeting...", then "Waiting for the host..." | |
| 4 | Host | Message in front of the eyes "Guest-xxxx wants to join"; tablet shows Accept / Decline | |
| 5 | Host: Accept | Guest is in the room at a side seat; both avatars visible to each other; both tablets list the attendees | |
| 6 | Host: Remove Guest (twice) | Guest sees the "removed" message and is back to "Not in a meeting" | |
| 7 | Guest joins again, host taps Decline | Guest sees "declined" | |
| 8 | Host: Lock Room, guest tries to join | Guest sees "locked" | |
| 9 | Host: Unlock, guest joins, host: End Meeting (twice) | Guest sees "The host ended the meeting." | |
| 10 | Guest joins, then quit the host app (or turn off its Wi-Fi) | Guest sees "Connection to the host was lost" (can take ~10 s) | |
| 11 | Drop a marker on the tablet buttons | Nothing is pressed | |

Please send: the steps that failed, any red Console errors (screenshot), and the lines starting with `[MeetingSession]`, `[MeetingDiscovery]` or `[MeetingNotice]`.

## Not verified yet (needs the real test)

- Finding the meeting on Quest (Android). The app now asks Android for Wi-Fi multicast permission and holds a "multicast lock" so broadcast packets are not dropped. This was not tried on a headset.
- Seat placement moves the `[BuildingBlock] Camera Rig`. If the locomotion system snaps you back, tell me.
- The Avatars sample errors from `main` (patch menu, double hands, E2) are separate and still need the checks listed in `FIX-AVATAR-SAMPLE-ERRORS.md`.
- Port 7777 (game) and 47777 (search) must not be blocked by a firewall.
