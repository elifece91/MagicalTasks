Add-Type -AssemblyName System.Drawing

$files = @(
    "C:\Projects\ToDoListApp\Resources\Images\fantasy_desk.png",
    "C:\Projects\ToDoListApp\Resources\Images\fantasy_library.png"
)

foreach ($file in $files) {
    if (Test-Path $file) {
        $tempFile = $file + ".tmp"
        $img = [System.Drawing.Image]::FromFile($file)
        $img.Save($tempFile, [System.Drawing.Imaging.ImageFormat]::Png)
        $img.Dispose()
        Move-Item -Path $tempFile -Destination $file -Force
        Write-Host "Fixed: $file"
    }
}
