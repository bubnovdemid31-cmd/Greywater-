# GreyWater · Island Textures

64 покрытия для Unity 6 HDRP. В каждом наборе восемь поверхностей. Для каждой есть материал для меша, слой Terrain и три PNG 1024 × 1024. Наборы можно смешивать в одном проекте, общие метаданные совпадают.

[Скачать интерактивный каталог](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/IslandTextures.html) и открыть в браузере. Внутри есть поиск, смена направления света и просмотр стыков. Для просмотра миниатюр интернет не нужен.

[Открыть все образцы в полном размере](Atlas.jpg) · [Масштабы и названия](Catalog.tsv) · [Инструкция](Guide.txt) · [Источники CC0](SOURCES.txt)

| Скачать ZIP | МиБ | Поверхности |
|---|---:|---|
| [01 · Луга и лес](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/01_Wild.zip) | 58.4 | Луговая трава, Трава на поляне, Сухая трава, Редкая трава, Лесная подстилка, Опавшие листья, Заболоченная поляна, Влажный грунт |
| [02 · Тропы и грунт](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/02_Trails.zip) | 54.0 | Протоптанная тропа, Каменистая тропа, Утоптанная земля, Гравийная дорога, Грунтовая колея, Грязь после дождя, Пахотная земля, Щепа у лесопилки |
| [03 · Пляжи и дно](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/03_Coast.zip) | 50.5 | Песок пляжа, Мокрый берег, Волнистое песчаное дно, Береговая галька, Песок с камнями, Ил озера, Речное дно, Камни с водорослями |
| [04 · Скалы и холмы](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/04_Rocks.zip) | 51.2 | Скалистый откос, Тёмная скала, Камни с лишайником, Мшистая скала, Каменная осыпь, Прибрежная скала, Щебень карьера, Каменистый луг |
| [05 · Дороги](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/05_Roads.zip) | 54.8 | Старый асфальт, Разбитая дорога, Заплаты битума, Асфальт с лужами, Гравийная обочина, Прерывистая линия, Двойная жёлтая, Пешеходный переход |
| [06 · Улицы и бордюры](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/06_Streets.zip) | 43.3 | Тротуарные плиты, Кирпичная дорожка, Брусчатка центра, Треснувший бетон, Бетонный бордюр, Жёлтый бордюр, Бело-серый бордюр, Замшелый бордюр |
| [07 · Промзона и порт](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/07_Depot.zip) | 41.4 | Бетон промзоны, Заросшая парковка, Доски причала, Рифлёный металл, Старый кирпич, Ржавый профлист, Разметка погрузки, Решётка ливневки |
| [08 · Переходы](https://github.com/bubnovdemid31-cmd/Greywater-/raw/refs/heads/main/IslandTextures/08_Fringes.zip) | 55.0 | Кромка прибоя, Берег реки, Опушка, Заросшая брусчатка, Зарастающий асфальт, Песок с травой, Разбитая лесная дорога, Болотный камень |

## Быстрый старт

1. Распакуй нужные ZIP в отдельную папку. Из `Assets` перенеси `GreyWaterSurfaces` и `GreyWaterSurfaces.meta` в папку `Assets` проекта. Сохрани внутренние `.meta`.
2. В режиме **Paint Texture** у Terrain выбери **Edit Terrain Layers → Add Layer**. Используй файл `.terrainlayer`. В HDRP для одного Terrain доступно до восьми слоёв.
3. На моделях используй файлы `.mat`. Разметка и тропы направлены вдоль V. Бордюр разворачивается вдоль U, четыре метра на один повтор. Рельеф бордюра, щебня и колеи задан картами. Меш и коллайдер нужно добавить отдельно.

Для одного Terrain на острове начни с Meadow, FrostGrass, PineFloor, PackedSoil, DarkRock, Shingle, WetSand и Riverbed. Дорожную разметку и бордюры удобнее наносить на отдельные меши. Переходы Shoulder, Bank, ForestEdge и Verge повторяются только по V. Для каждой из остальных поверхностей предусмотрен повтор по U и V.

## Скачать все восемь пакетов через PowerShell

Команды создадут новую папку в текущем каталоге. При повторном запуске выбери другую папку. Для загрузки понадобится около 410 МиБ, для загрузки вместе с распаковкой около 820 МиБ.

```powershell
$ErrorActionPreference = 'Stop'
$root = New-Item -ItemType Directory -Path './GreyWater-Textures'
$url = 'https://raw.githubusercontent.com/bubnovdemid31-cmd/Greywater-/main/IslandTextures'
$checks = (Invoke-RestMethod "$url/SHA256SUMS.txt") -split '\r?\n'
foreach ($row in $checks) {
    if ($row -match '^([0-9a-f]{64})  ([0-9]{2}_[a-zA-Z]+[.]zip)$') {
        $hash = $Matches[1]
        $name = $Matches[2]
        $local = Join-Path $root.FullName $name
        Invoke-WebRequest -UseBasicParsing -Uri "$url/$name" -OutFile $local
        if ((Get-FileHash $local -Algorithm SHA256).Hash -ne $hash) { throw "Invalid ZIP $name" }
        Expand-Archive -LiteralPath $local -DestinationPath $root.FullName -Force
    }
}
```

## Каталог

![Образцы материалов под направленным светом](Atlas.jpg)

Оригинальные карты взяты из библиотеки Poly Haven (CC0). В наборе используются изменённые оттенки и свойства поверхностей, процедурные маски, переходы и дорожная разметка. Список авторов сканов и ссылки находятся в [SOURCES.txt](SOURCES.txt). Образцы визуализированы отдельно от Unity. Импорт в редакторе Unity 6 HDRP ещё не проверен.
