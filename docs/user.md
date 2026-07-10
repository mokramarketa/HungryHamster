# Uživatelská dokumentace
## Hungry Hamster

* Autor: Markéta Mokrá

### Obsah

1. Popis hry

2. Požadavky a spuštění

3. Návod k použití

### 1. Popis hry

Program je jednoduchá 2D hra na motiv Hungry Horace.
Hráč ovládá křečka, který se snaží utéct z klece přes tři úrovně.
V každé úrovni musí sníst všechno rozházené jídlo, aby se otevřel východ, a přitom se nenechat chytit kočkami.
Křeček má tři životy a k dispozici zvláštní „zkažený oříšek“, po kterém ho kočky na chvíli přestanou chytat.
Hra probíhá v okně a hráč ji ovládá klávesnicí.

Hra má tři úrovně, které se od sebe liší tématem i obtížností a postupně přitvrzují. První úroveň Klec slouží jako tutoriál – nejsou v ní žádné příšery, takže si hráč v klidu vyzkouší pohyb, sbírání jídla a průchod tunelem. Ve druhé úrovni Pokoj přibude jedna pomalejší kočka, které se dá ještě snadno vyhnout. Třetí úroveň Zahrada je nejtěžší – honí hráče dvě rychlejší kočky, takže je potřeba mít promyšlenou trasu.

### 2. Požadavky a spuštění

* Prostředí: Windows, .NET (Windows Forms).

* Knihovny: Program používá pouze standardní knihovny .NET.

* Spuštění: Přejděte do složky `HungryHamster` a spusťte příkaz `dotnet run`.

* Datové soubory: vedle programu musí ležet `plan.txt` (úrovně) a `ikonky.png` (grafika); nepovinně `uvod.png`, `vyhra.png`, `prohra.png` (obrazovky). Bez `plan.txt` a `ikonky.png` se hra nespustí.

### 3. Návod k použití

Po spuštění se objeví úvodní obrazovka. Kliknutím myší nebo stisknutím Enteru začne první úroveň.

Křeček se pohybuje nepřetržitě zvoleným směrem. Směr se zadává šipkami ← ↑ → ↓ a drží, dokud hráč nezvolí jiný nebo dokud křeček nenarazí do zdi.

Vlevo nahoře se zobrazuje číslo a název úrovně, počet životů a kolik jídla ještě zbývá sníst. Plocha okolo bludiště má barvu podle úrovně (klec hnědá, pokoj oranžový, zahrada zelená).

Cílem každé úrovně je sníst všechno jídlo. Jakmile je snědené, otevře se východ a vstupem do něj se přejde do další úrovně.

Po hrací ploše se pohybují kočky, které křečka pronásledují. Když se křečka dotknou, ztrácí jeden život a spolu s kočkama se vrací na startovní pozice; snědené jídlo zůstává snědené. Po ztrátě všech tří životů hra končí prohrou.

Sní-li křeček zvláštní oříšek (power-up), příšery po omezenou dobu utíkají a nemohou ho chytit.

Na okrajích map jsou tunely: vstupem do tunelu se křeček přenese na jeho druhý konec.

Dokončením třetí úrovně hráč vyhrává. Na výherní i prohrávací obrazovce se kliknutím nebo Enterem vrátíte na úvod, odkud lze spustit novou hru.