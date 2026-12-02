# Missing binary assets

The project snapshot (`MRQ-2026-09-22_13-20-22-main`) was downloaded as a ZIP. Six Git LFS files in it were only ~130-byte LFS pointer stubs, not the real files. The stubs were removed from this repository on 2026-12-02. Their `.meta` files (where they exist) are kept to preserve the original Unity GUIDs.

| File | Real size (from pointer) | Needed for |
|---|---|---|
| `Assets/StreamingAssets/Oculus/OvrAvatar2Assets.zip` | 7,604,252 bytes | Meta Avatars SDK avatar data |
| `Assets/StreamingAssets/BehaviorAssets/avatarAnimation.behavior.zip` | 538 bytes | Meta Avatars SDK animation behavior |
| `Assets/StreamingAssets/BehaviorAssets/blendedAnimation.behavior.zip` | see pointer in snapshot | Meta Avatars SDK animation behavior |
| `Assets/StreamingAssets/BehaviorAssets/blendedTrackingAnchoredAnimation.behavior.zip` | see pointer in snapshot | Meta Avatars SDK animation behavior |
| `Assets/TutorialInfo/Icons/URP.png` | small | Unity template readme icon only |
| `screenshot.png` | 14,432 bytes | Documentation image only |

**Effect:** Meta avatars will likely fail to load until the four avatar files are restored. These normally come from the Meta Avatars SDK 40.0.1 package; how they are restored must be verified on the Unity PC (tracked in `plan.md`).

When the real files are restored, commit them normally; `.gitattributes` stores them in Git LFS automatically.
