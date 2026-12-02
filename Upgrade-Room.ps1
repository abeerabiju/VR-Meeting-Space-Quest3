# Adds serialized native geometry directly, so the upgraded room is visible on opening the scene.
# Run once against the original scene. Does not need Unity or alter gameplay scripts.
$ErrorActionPreference = 'Stop'
$scenePath = Join-Path $PSScriptRoot 'Assets/Scenes/SampleScene.unity'
$sceneText = [IO.File]::ReadAllText($scenePath)
if ($sceneText.Contains('m_Name: Room_ArchitecturalUpgrade')) {
    Write-Output 'Room upgrade already applied.'
    return
}
$materialDir = Join-Path $PSScriptRoot 'Assets/Materials/GeneratedBoardroom'
function New-RoomMaterial([string]$name, [string]$color, [string]$smoothness = '0.25', [bool]$emissive = $false) {
    $source = if ($emissive) { 'LightPanel.mat' } else { 'WallMat.mat' }
    $material = [IO.File]::ReadAllText((Join-Path $materialDir $source))
    $material = [regex]::Replace($material, '  m_Name: [^\r\n]+', "  m_Name: $name")
    foreach ($property in @('_BaseColor', '_Color')) {
        $material = [regex]::Replace($material, "(?m)(    - ${property}: )\{[^}]+\}", ('${1}' + $color))
    }
    $material = [regex]::Replace($material, '(?m)(    - _Smoothness: )[^\r\n]+', ('${1}' + $smoothness))
    if ($emissive) {
        $material = [regex]::Replace($material, '(?m)(    - _EmissionColor: )\{[^}]+\}', ('${1}' + $color))
    }
    $guid = [guid]::NewGuid().ToString('N')
    [IO.File]::WriteAllText((Join-Path $materialDir "$name.mat"), $material)
    [IO.File]::WriteAllText((Join-Path $materialDir "$name.mat.meta"), "fileFormatVersion: 2`nguid: $guid`nNativeFormatImporter:`n  externalObjects: {}`n  mainObjectFileID: 2100000`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
    return $guid
}
$walnut = New-RoomMaterial 'Upgrade_Walnut' '{r: 0.23, g: 0.12, b: 0.07, a: 1}' '0.32'
$navy = New-RoomMaterial 'Upgrade_AcousticNavy' '{r: 0.055, g: 0.11, b: 0.15, a: 1}' '0.12'
$brass = New-RoomMaterial 'Upgrade_Champagne' '{r: 0.58, g: 0.43, b: 0.25, a: 1}' '0.55'
$carpet = New-RoomMaterial 'Upgrade_Carpet' '{r: 0.13, g: 0.19, b: 0.21, a: 1}' '0.05'
$warm = New-RoomMaterial 'Upgrade_WarmLight' '{r: 1.3, g: 1.05, b: 0.75, a: 1}' '0.25' $true

# Clone this project's own native cube serialization, including its URP renderer settings.
$template = [regex]::Match($sceneText, '(?s)--- !u!1 &302872946\r?\n.*?(?=--- !u!1 &308114999)').Value
if (-not $template.Contains('m_Name: DoorHeaderTrim')) { throw 'Expected native cube template was not found.' }
$template = [regex]::Replace($template, '(?s)--- !u!65 &302872949\r?\n.*?(?=--- !u!)', '')
$template = [regex]::Replace($template, '  - component: \{fileID: 302872949\}\r?\n', '')
$rootId = [long]8000000000000
$rootTransform = $rootId + 1
$script:nextId = $rootId + 10
$script:children = [System.Collections.Generic.List[long]]::new()
$script:blocks = [System.Collections.Generic.List[string]]::new()
function Add-RoomCube([string]$name, [double]$x, [double]$y, [double]$z, [double]$sx, [double]$sy, [double]$sz, [string]$materialGuid) {
    $id = $script:nextId; $script:nextId += 10
    $object = $template
    $map = @{ '302872946' = $id; '302872947' = ($id + 1); '302872948' = ($id + 2); '302872950' = ($id + 3) }
    foreach ($old in $map.Keys) { $object = $object.Replace($old, [string]$map[$old]) }
    $object = $object.Replace('m_Name: DoorHeaderTrim', "m_Name: $name")
    $object = $object.Replace('m_Father: {fileID: 869469265}', "m_Father: {fileID: $rootTransform}")
    $culture = [Globalization.CultureInfo]::InvariantCulture
    $position = "{x: $($x.ToString($culture)), y: $($y.ToString($culture)), z: $($z.ToString($culture))}"
    $scale = "{x: $($sx.ToString($culture)), y: $($sy.ToString($culture)), z: $($sz.ToString($culture))}"
    $object = [regex]::Replace($object, '(m_LocalPosition: )\{[^}]+\}', ('${1}' + $position))
    $object = [regex]::Replace($object, '(m_LocalScale: )\{[^}]+\}', ('${1}' + $scale))
    $object = $object.Replace('6758bc177185b2543bd2e68bd4dbb3d6', $materialGuid)
    $object = $object.Replace('m_CastShadows: 1', 'm_CastShadows: 0')
    $script:children.Add($id + 1); $script:blocks.Add($object)
}

# Presentation wall: dark backing, walnut fins and a warm framing band, behind the whiteboard.
Add-RoomCube 'Presentation_Backdrop' 0 1.6 5.96 6.8 2.8 0.07 $navy
for ($i = 0; $i -lt 32; $i++) {
    Add-RoomCube "Walnut_Fin_$i" (-3.22 + $i * 0.208) 1.6 5.88 0.075 2.8 0.09 $walnut
}
Add-RoomCube 'Presentation_Header' 0 3.02 5.81 6.9 0.045 0.045 $warm
Add-RoomCube 'Presentation_LowTrim' 0 0.19 5.81 6.9 0.045 0.045 $brass

# Soft acoustic surfaces leave the doorway and existing paintings clear.
foreach ($z in @(-4.5, -2.8, 2.8, 4.5)) {
    Add-RoomCube "Acoustic_Right_$z" 3.95 1.65 $z 0.07 1.7 1.05 $navy
    Add-RoomCube "Acoustic_Right_Accent_$z" 3.9 0.77 $z 0.035 0.025 1.05 $brass
}
foreach ($z in @(-1.5, 3.4, 5.05)) {
    Add-RoomCube "Acoustic_Left_$z" -3.95 1.65 $z 0.07 1.7 1.0 $navy
}

# Under-table textile zone and flush brass edge. No added colliders on decorative geometry.
Add-RoomCube 'Conference_Carpet' 0 0.006 0 3.85 0.01 5.6 $carpet
foreach ($x in @(-1.94, 1.94)) { Add-RoomCube "Carpet_Edge_$x" $x 0.012 0 0.025 0.012 5.65 $brass }
foreach ($z in @(-2.82, 2.82)) { Add-RoomCube "Carpet_End_$z" 0 0.012 $z 3.9 0.012 0.025 $brass }

# Ceiling lighting is emissive geometry, avoiding additional realtime shadow-casting lights.
foreach ($x in @(-1.65, 1.65)) {
    Add-RoomCube "Ceiling_Rail_$x" $x 3.14 0 0.09 0.07 8.4 $navy
    Add-RoomCube "Ceiling_Light_$x" $x 3.095 0 0.055 0.015 8.1 $warm
}
foreach ($x in @(-3.9, 3.9)) { Add-RoomCube "Wall_Crown_$x" $x 3.04 0 0.045 0.035 11.7 $brass }

# Lounge wall and console behind the existing sofa.
Add-RoomCube 'Lounge_BackPanel' 0 1.55 -5.96 4.3 1.75 0.07 $navy
Add-RoomCube 'Lounge_FloatingShelf' 0 0.92 -5.65 4.5 0.08 0.45 $walnut
Add-RoomCube 'Lounge_ShelfAccent' 0 0.865 -5.44 4.35 0.02 0.025 $warm
for ($i = 0; $i -lt 7; $i++) {
    Add-RoomCube "Lounge_Art_$i" (-1.44 + $i * 0.48) (1.6 + ($i % 3) * 0.1) -5.89 0.18 (0.35 + ($i % 3) * 0.18) 0.035 $brass
}

$childLines = ($script:children | ForEach-Object { "  - {fileID: $_}" }) -join "`n"
$root = @"
--- !u!1 &$rootId
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: $rootTransform}
  m_Layer: 0
  m_Name: Room_ArchitecturalUpgrade
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &$rootTransform
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: $rootId}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children:
$childLines
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
"@
$marker = '--- !u!1660057539 &9223372036854775807'
$sceneText = $sceneText.Replace($marker, $root + "`n" + ($script:blocks -join "") + $marker)
$sceneText = $sceneText.TrimEnd() + "`n  - {fileID: $rootTransform}`n"
[IO.File]::WriteAllText($scenePath, $sceneText)
Write-Output "Room upgraded: $($script:children.Count) decorative meshes, 5 materials, no new gameplay scripts."
