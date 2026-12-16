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

## Update 2026-12-16: test with ONE headset and ONE PC (no hotspot needed)

Both copies of the app run on the same PC, so no Wi-Fi or hotspot is needed.

1. **Make the guest copy:** File > Build Profiles > **Windows** > Build. Save it in a folder such as `Builds/Guest` (outside `Assets`).
   Do not switch the project's platform permanently; switch back to Android afterwards if you change it.
2. **Start the host:** press Play in the Unity Editor (headset on, Link connected). Press **1** on the keyboard (or tap Start Meeting on the tablet).
3. **Start the guest:** double-click the built `.exe`. It opens as a normal window **without VR** (so it does not take the headset away from the Editor). Click into the window and press **2** (Join).
4. **Back on the host:** press **3** (Accept), or tap Accept on the tablet in VR.
5. Try the rest with the keys: 5 Remove guest, 6 Lock, 7 End meeting, 8 Leave, 4 Decline, 9 Cancel.
6. If Windows Firewall asks about Unity or the `.exe`, click **Allow**.

Keys (Editor and Windows builds only, never in the Quest app):

| Key | Action | Key | Action |
|---|---|---|---|
| 1 | Start meeting (host) | 6 | Lock / unlock room |
| 2 | Join meeting (guest) | 7 | End meeting |
| 3 | Accept request | 8 | Leave meeting |
| 4 | Decline request | 9 | Cancel search / join |
| 5 | Remove last guest | F1 | Hide / show the help box |

A help box in the top-left corner of the window shows the keys, the current state and the attendees.

## Update 2026-12-16 (2): simpler one-PC test

The first one-PC try said "No meeting found". Now there is a key that skips the search:

1. Editor: Play, click the Game window, press **1** (help box: "Hosting").
2. Guest `.exe` (now opens as a normal 1280x720 window, shows the room; move with WASD / arrows, turn with Q/E): press **0** = join on this PC.
3. Editor: press **3** (accept).
4. Screenshot both windows. Then Editor: **7** (end) and screenshot the guest.

Key **2** (search the Wi-Fi) is still there for the later two-headset test.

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
