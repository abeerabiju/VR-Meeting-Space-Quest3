# Adds three built-in avatars directly to the scene.
# Run once against the upgraded scene. Does not need Unity or alter gameplay scripts.
$ErrorActionPreference = 'Stop'
$scenePath = Join-Path $PSScriptRoot 'Assets/Scenes/SampleScene.unity'
$sceneText = [IO.File]::ReadAllText($scenePath)
if ($sceneText.Contains('m_Name: Room_BuiltInAvatars')) {
    Write-Output 'Avatars already added.'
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
$ink = New-RoomMaterial 'Avatar_Ink' '{r: 0.07, g: 0.08, b: 0.11, a: 1}'
$cream = New-RoomMaterial 'Avatar_Cream' '{r: 0.88, g: 0.81, b: 0.67, a: 1}'
$teal = New-RoomMaterial 'Avatar_Teal' '{r: 0.07, g: 0.43, b: 0.42, a: 1}'
$clay = New-RoomMaterial 'Avatar_Clay' '{r: 0.61, g: 0.24, b: 0.13, a: 1}'
$plum = New-RoomMaterial 'Avatar_Plum' '{r: 0.32, g: 0.23, b: 0.49, a: 1}'
$skin1 = New-RoomMaterial 'Avatar_SkinWarm' '{r: 0.58, g: 0.34, b: 0.21, a: 1}'
$skin2 = New-RoomMaterial 'Avatar_SkinDeep' '{r: 0.36, g: 0.20, b: 0.14, a: 1}'
$skin3 = New-RoomMaterial 'Avatar_SkinLight' '{r: 0.78, g: 0.54, b: 0.40, a: 1}'
# Clone this project's own native cube serialization, including its URP renderer settings.
$template = [regex]::Match($sceneText, '(?s)--- !u!1 &302872946\r?\n.*?(?=--- !u!1 &308114999)').Value
if (-not $template.Contains('m_Name: DoorHeaderTrim')) { throw 'Expected native cube template was not found.' }
$template = [regex]::Replace($template, '(?s)--- !u!65 &302872949\r?\n.*?(?=--- !u!)', '')
$template = [regex]::Replace($template, '  - component: \{fileID: 302872949\}\r?\n', '')
$rootId = [long]8100000000000
$rootTransform = $rootId + 1
$script:nextId = $rootId + 10
$script:children = [System.Collections.Generic.List[long]]::new()
$script:blocks = [System.Collections.Generic.List[string]]::new()
function Add-RoomCube([string]$name, [double]$x, [double]$y, [double]$z, [double]$sx, [double]$sy, [double]$sz, [string]$materialGuid, [int]$mesh = 10202, [double]$roll = 0) {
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
    $object = $object.Replace('fileID: 10202, guid: 0000000000000000e000000000000000', "fileID: $mesh, guid: 0000000000000000e000000000000000")
    if ($roll -ne 0) {
        $angle = $roll * [Math]::PI / 360
        $qz = [Math]::Sin($angle).ToString($culture); $qw = [Math]::Cos($angle).ToString($culture)
        $object = [regex]::Replace($object, '(m_LocalRotation: )\{[^}]+\}', ('${1}' + "{x: 0, y: 0, z: $qz, w: $qw}"))
    }
    $script:children.Add($id + 1); $script:blocks.Add($object)
}

# Three stylized room occupants face the entrance side of the boardroom.
function Add-Avatar([string]$name, [double]$x, [double]$z, [string]$jacket, [string]$skin, [double]$height) {
    Add-RoomCube "${name}_Jacket" $x ($height - 0.49) $z 0.43 0.30 0.27 $jacket 10208
    Add-RoomCube "${name}_Neck" $x ($height - 0.19) $z 0.11 0.075 0.11 $skin 10208
    Add-RoomCube "${name}_Head" $x ($height - 0.04) $z 0.25 0.29 0.24 $skin 10207
    Add-RoomCube "${name}_Hair" $x ($height + 0.055) ($z + 0.022) 0.254 0.13 0.22 $ink 10207
    Add-RoomCube "${name}_Badge" ($x + 0.10) ($height - 0.39) ($z - 0.134) 0.068 0.045 0.012 $cream
    foreach ($side in @(-1, 1)) {
        Add-RoomCube "${name}_Eye_$side" ($x + $side * 0.045) ($height - 0.028) ($z - 0.111) 0.021 0.027 0.017 $ink 10207
        Add-RoomCube "${name}_Sleeve_$side" ($x + $side * 0.232) ($height - 0.51) $z 0.13 0.22 0.13 $jacket 10208 ($side * 11)
        Add-RoomCube "${name}_Hand_$side" ($x + $side * 0.276) ($height - 0.75) ($z - 0.026) 0.106 0.14 0.108 $skin 10207
        Add-RoomCube "${name}_Trouser_$side" ($x + $side * 0.103) (($height - 0.69) / 2 + 0.075) $z 0.175 (($height - 0.69) / 2) 0.19 $ink 10208
        Add-RoomCube "${name}_Shoe_$side" ($x + $side * 0.103) 0.065 ($z - 0.055) 0.183 0.13 0.29 $ink 10207
    }
}
Add-Avatar 'Host_Ari' -2.6 3.5 $teal $skin1 1.71
Add-Avatar 'Guest_Jules' 2.65 3.35 $clay $skin2 1.63
Add-Avatar 'Guest_Sam' 3.27 -2.85 $plum $skin3 1.76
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
  m_Name: Room_BuiltInAvatars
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
Write-Output "Avatars added: $($script:children.Count) decorative meshes, 8 materials, no new gameplay scripts."


