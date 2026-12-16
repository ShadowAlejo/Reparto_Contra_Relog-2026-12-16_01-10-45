$ErrorActionPreference = 'Stop'
$projectRoot = 'C:/Users/Alejo/Videojuegos/Proyecto_U2'
$docPath = Join-Path $projectRoot 'DOCUMENTACION_PROYECTO.md'
$sb = [System.Text.StringBuilder]::new()
$deps = @(Get-Content (Join-Path $projectRoot 'Captures/project-dependencies.txt') -Encoding UTF8)
$prefabs = @(Get-ChildItem (Join-Path $projectRoot 'Assets') -Recurse -File -Filter '*.prefab' | Sort-Object FullName)
$scripts = @(Get-ChildItem (Join-Path $projectRoot 'Assets') -Recurse -File -Filter '*.cs' | Sort-Object FullName)
function RelativePath($file) { $file.FullName.Substring($projectRoot.Length + 1).Replace('\','/') }
[void]$sb.AppendLine('### A. Resumen cuantitativo de Assets')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('| Carpeta | Prefabs disponibles | Scripts C# | Recursos referenciados por las tres escenas |')
[void]$sb.AppendLine('|---|---:|---:|---:|')
foreach ($dir in (Get-ChildItem (Join-Path $projectRoot 'Assets') -Directory | Sort-Object Name)) {
    $prefix = 'Assets/' + $dir.Name + '/'
    $np = @($prefabs | Where-Object { (RelativePath $_).StartsWith($prefix) }).Count
    $ns = @($scripts | Where-Object { (RelativePath $_).StartsWith($prefix) }).Count
    $nd = @($deps | Where-Object { $_.StartsWith($prefix) }).Count
    [void]$sb.AppendLine('| `' + $prefix + '` | ' + $np + ' | ' + $ns + ' | ' + $nd + ' |')
}
[void]$sb.AppendLine('')
[void]$sb.AppendLine('La columna de referencias procede de AssetDatabase.GetDependencies recursivo sobre MenuLobby, Barrio y ZonaIndustrial. No cuenta todos los usos por código, herramientas del Editor ni copias de objetos con prefab desempaquetado. Un cero no autoriza a borrar una carpeta. Las DLL no se cuentan como scripts C#.')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('### B. Jerarquías inspeccionadas y destinos')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('Árboles extraídos del Editor hasta tres niveles bajo cada raíz. Los puntos suspensivos indican descendientes no desplegados; no se omiten los grupos principales. Entre corchetes aparecen componentes, y se indica si un objeto tiene activeSelf desactivado.')
[void]$sb.AppendLine('')
$inventory = Get-Content (Join-Path $projectRoot 'Captures/project-scene-inventory.md') -Raw -Encoding UTF8
foreach ($section in [regex]::Split($inventory, '(?m)(?=^## )')) {
    if ([string]::IsNullOrWhiteSpace($section)) { continue }
    $name = [regex]::Match($section, '^## (\w+)').Groups[1].Value
    $tree = [regex]::Match($section, '(?s)```text\r?\n.*?```').Value
    $points = [regex]::Match($section, '(?s)Puntos de entrega:.*$').Value.Trim()
    [void]$sb.AppendLine('<details>')
    [void]$sb.AppendLine('<summary>' + $name + ': jerarquía y listado de entregas</summary>')
    [void]$sb.AppendLine('')
    [void]$sb.AppendLine($tree)
    [void]$sb.AppendLine('')
    [void]$sb.AppendLine($points)
    [void]$sb.AppendLine('')
    [void]$sb.AppendLine('</details>')
    [void]$sb.AppendLine('')
}
[void]$sb.AppendLine('### C. Catálogo completo de prefabs')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('Total de archivos .prefab encontrados: **' + $prefabs.Count + '**. Se listan también recursos de demostración de proveedores. «Referencia de escena» indica presencia en las dependencias recursivas inspeccionadas; no equivale a una instancia visible ni a una lista exhaustiva de objetos construidos por scripts.')
[void]$sb.AppendLine('')
foreach ($group in ($prefabs | Group-Object { (RelativePath $_).Split('/')[1] } | Sort-Object Name)) {
    [void]$sb.AppendLine('<details>')
    [void]$sb.AppendLine('<summary>' + $group.Name + ' — ' + $group.Count + ' prefabs</summary>')
    [void]$sb.AppendLine('')
    [void]$sb.AppendLine('| Ruta exacta | Referencia de escena |')
    [void]$sb.AppendLine('|---|---|')
    foreach ($file in $group.Group) {
        $path = RelativePath $file
        $used = if ($deps -contains $path) { 'Sí' } else { 'No detectada' }
        [void]$sb.AppendLine('| [' + $path + '](<' + $path + '>) | ' + $used + ' |')
    }
    [void]$sb.AppendLine('')
    [void]$sb.AppendLine('</details>')
    [void]$sb.AppendLine('')
}
[void]$sb.AppendLine('### D. Índice completo de scripts C# importados')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('Total: **' + $scripts.Count + '** archivos C#. Las responsabilidades de cada script propio están explicadas en la sección 4. Este índice adicional permite localizar también implementaciones internas, utilidades y ejemplos de los proveedores; no atribuye a cada archivo de terceros una función en el juego si no se ha verificado.')
[void]$sb.AppendLine('')
foreach ($group in ($scripts | Group-Object { (RelativePath $_).Split('/')[1] } | Sort-Object Name)) {
    [void]$sb.AppendLine('<details>')
    [void]$sb.AppendLine('<summary>' + $group.Name + ' — ' + $group.Count + ' scripts</summary>')
    [void]$sb.AppendLine('')
    foreach ($file in $group.Group) {
        $path = RelativePath $file
        [void]$sb.AppendLine('- [' + $path + '](<' + $path + '>)')
    }
    [void]$sb.AppendLine('')
    [void]$sb.AppendLine('</details>')
    [void]$sb.AppendLine('')
}
[System.IO.File]::AppendAllText($docPath, $sb.ToString(), [System.Text.UTF8Encoding]::new($false))
[pscustomobject]@{ Document=$docPath; Prefabs=$prefabs.Count; Scripts=$scripts.Count; Bytes=(Get-Item $docPath).Length }
