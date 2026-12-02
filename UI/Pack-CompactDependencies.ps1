#Requires -Version 7.4
param(
    [Parameter(Mandatory)][string]$InputList,
    [Parameter(Mandatory)][string]$Destination
)

$ErrorActionPreference = 'Stop'
$archivePath = [IO.Path]::GetFullPath($Destination)
$temporaryPath = "$archivePath.$([guid]::NewGuid().ToString('N')).tmp"
try {
    $archive = [IO.Compression.ZipFile]::Open($temporaryPath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($line in [IO.File]::ReadLines($InputList)) {
            $sourcePath, $entryName = $line -split '\|', 2
            $sourceFile = [IO.FileInfo]::new($sourcePath)
            if (!$sourceFile.Exists) { throw "Missing build input $sourcePath" }
            $entry = $archive.CreateEntry($entryName.Replace('\', '/'), [IO.Compression.CompressionLevel]::NoCompression)
            $entry.LastWriteTime = $sourceFile.LastWriteTime
            $entry.Comment = 'br:' + $sourceFile.Length.ToString([cultureinfo]::InvariantCulture)
            $encoder = [IO.Compression.BrotliStream]::new($entry.Open(), [IO.Compression.CompressionLevel]::SmallestSize)
            try {
                $inputStream = $sourceFile.OpenRead()
                try { $inputStream.CopyTo($encoder) } finally { $inputStream.Dispose() }
            } finally { $encoder.Dispose() }
        }
    } finally { $archive.Dispose() }
    [IO.File]::Move($temporaryPath, $archivePath, $true)
} finally {
    [IO.File]::Delete($temporaryPath)
}
