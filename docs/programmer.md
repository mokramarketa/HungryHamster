# Programátorská dokumentace
## Hungry Hamster 

*Autor: Markéta Mokrá*

### Obsah
1. Popis hry
2. Struktura programu
3. Datové struktury
4. Logika hry
5. Logika příšer
6. Vstup a výstup

## 1. Popis hry

Program realizuje 2D hru na motiv Hungry Horace v okně (Windows Forms).
Hráč ovládá křečka `H`, který přes tři úrovně sbírá jídlo a utíká před příšerami(kočkami) `<^>v`.
Program dodržuje herní pravidla: nepřetržitý pohyb, pojídání jídla, otevření východu po snědení všeho, pronásledování příšerami(kočkami), power-up, tunely, tři životy a přechody mezi úrovněmi.

## 2. Struktura programu

### Hlavní koncept
Hra stojí na třech principech:

* **Mřížka mapy** – herní plocha je 2D pole znaků, ve kterém je uložena statická část hry (zdi, jídlo, power-up, východ, tunel).

* **Pohyblivé objekty** – křeček a příšery se v mřížce neukládají, vedou se zvlášť a kreslí se přes ni. Díky tomu příšera, která přejde přes jídlo, toto jídlo nesmaže.

* **Herní smyčka** – časovač v pravidelných ticích posune všechny pohyblivé objekty a překreslí celou scénu.

Zvolen je objektově orientovaný přístup v jazyce C#.

### Rozdělení do souborů

Program je rozdělen do těchto souborů:

* `Program.cs` – vstupní bod aplikace; spustí herní okno `Form1`.

* `Form1.cs` – herní okno. Obsahuje třídu `Form1`, ve které je herní smyčka (obsluha časovače), přepínání mezi obrazovkami (úvod / hra / výhra / prohra), ovládání klávesnicí a myší a vykreslení úvodní, výherní a prohrávací obrazovky.

* `Form1.Designer.cs` – automaticky generovaný popis okna (tlačítko, časovač, velikost okna, napojení událostí).

* `Hra.cs` – veškerá herní logika. Obsahuje třídy `Prvek`, `PohyblivyPrvek`, `Krecek`, `Prisera` a `Mapa` a výčtové typy `Stav` a `StisknutaSipka`.

Kromě zdrojových souborů program ke svému běhu potřebuje datové soubory `plan.txt` (úrovně) a `ikonky.png` (grafika); nepovinně `uvod.png`, `vyhra.png`, `prohra.png` (obrazovky).

Tahy (pohyby) se generují z aktuálního stavu mapy, bez ukládání historie.

### Přehled tříd

#### Třída Prvek a PohyblivyPrvek
*Abstraktní základ pro všechny herní objekty.*

* `Prvek` je společný předek všech prvků.

* `PohyblivyPrvek` z něj dědí a přidává pozici `x`, `y`, směr `Smer` a metodu `UdelejKrok()`, kterou každý potomek plní po svém. Uchovává i předchozí pozici (`predchoziX`, `predchoziY`) pro detekci kolize.

#### Třída Krecek
*Reprezentuje hrdinu ovládaného hráčem.*

* Pohybuje se nepřetržitě; pamatuje si aktuální směr a z klávesnice bere směr požadovaný.

* `UdelejKrok()` řeší bufferovaný směr, pohyb, pojídání a průchod tunelem.

* `VratNaStart()` vrátí křečka na startovní pozici po chycení.

#### Třída Prisera
*Reprezentuje nepřítele- kočku, která pronásleduje křečka.*

* `krokKazdy` řídí rychlost příšery (počet tiků na jeden krok).

* `UdelejKrok()` vybírá směr pronásledování, případně útěku.

* `VratNaStart()` vrátí příšeru na startovní pozici.

#### Třída Mapa
*Zapouzdřuje celou logiku a stav hry; je to nejdůležitější třída.*

* Drží mřížku mapy, seznam příšer, křečka, seznam tunelů, načtené úrovně a grafiku.

* Poskytuje operace pro pohyb (`MuzeKrecek`, `MuzePrisera`), pojídání (`KrecekVstoupil`), kolize (`ZkontrolujKolize`, `ZtratZivot`), tunely (`JeTunel`, `DruhyKonecTunelu`), načítání (`NactiVsechnyLevely`, `NactiLevel`, `NactiIkonky`) a vykreslování (`VykresliSe`).

* Metoda `PohniVsemiPrvky` představuje jeden krok hry (posun všech objektů a kontrola kolizí).

## 3. Datové struktury
### Reprezentace mapy

Mapa je 2D pole znaků `char[,] plan`, ve kterém je uložena pouze **statická** část hry (zdi, jídlo, východ, tunel, prázdno). Pohyblivé objekty (křeček, příšery) se v poli neukládají – vedou se zvlášť a kreslí se jako vrstva navrch.

Význam znaků:

* (mezera) prázdná chodba
* `X` zeď
* `.` jídlo
* `*` power-up (také se počítá jako jídlo)
* `H` křeček
* `<` `^` `>` `v` příšera a její směr
* `E` zavřený východ, `e` otevřený východ
* `T` tunel

### Další struktury

* `List<Prisera> prisery` – příšery v úrovni.

* `Krecek krecek` – hrdina (veden zvlášť).

* `List<Point> tunely` – pozice tunelových políček (párují se 0–1, 2–3, …).

* `List<SyrovyLevel> levely` – všechny úrovně v textové podobě; umožňuje přechod mezi úrovněmi a restart.

* `Bitmap[] ikonky`, `Bitmap buffer` – rozřezané ikonky a skrytá bitmapa.

* `ZbyvaJidla`, `Zivoty`, `stav`, `panikaCasovac` – stav hry.

## 4. Logika hry

* Herní smyčku řídí časovač. Metoda `PohniVsemiPrvky` v každém tiku posune křečka i příšery a zavolá kontrolu kolizí.

* Pohyb křečka (`Krecek.UdelejKrok`) používá bufferovaný směr: umí-li křeček zabočit do požadovaného směru, přepne se do něj, jinak pokračuje dosavadním. Metody `MuzeKrecek` a `MuzePrisera` říkají, kam se smí vstoupit.

* Pojídání řeší `KrecekVstoupil`: na políčku s `.` nebo `*` sníží počet zbývajícího jídla, u `*` navíc spustí power-up. Po snědení všeho zavolá `OtevriVychod`, který změní `E` na `e`.

* Kolize (`ZkontrolujKolize`) porovnává pozice křečka a příšer. Ošetřuje i „prohození“ – případ, kdy si křeček a příšera v jednom tiku vymění políčka. Chycení řeší `ZtratZivot`, který ubere život a vrátí všechny na start; při nule životů nastaví prohru.

* Tunely řeší `JeTunel` a `DruhyKonecTunelu`: vstup do tunelu přenese křečka na druhý konec páru a nechá ho vyjet ve stejném směru.

* Přechod úrovně (`DokoncenLevel`): vstup do otevřeného východu načte další úroveň, nebo u poslední úrovně nastaví výhru.

## 5. Logika příšer (koček)

Příšery používají jednoduché „hladové“ pronásledování:

1. Příšera si zjistí volné směry, kam smí vstoupit (`MuzePrisera`).

2. Z nich vybere ten, který nejvíc zkracuje manhattanskou vzdálenost ke křečkovi.

3. Aby nekmitala na místě, nesmí se hned otočit zpět; couvání je povoleno jen ve slepé uličce jako záloha.

4. Je-li aktivní power-up (`PanikaAktivni`), kritérium se obrátí a příšera vzdálenost naopak zvětšuje (utíká). V tomto stavu křečka nechytí.

Rychlost je dána polem `krokKazdy` (v pozdějších úrovních menší, tj. příšery rychlejší). Inteligence počítače není poziční – nijak nehodnotí, zda je tah strategicky výhodný. Jeho logika spočívá pouze v dodržení pravidel a v pronásledování nebo úprku. Chytřejší variantou by bylo hledání nejkratší cesty (BFS).

## 6. Vstup a výstup
### Vstup

Program čte data ze souborů:

* `plan.txt` – úrovně. Formát: řádek se šířkou, řádek s výškou a poté „výška“ řádků po „šířka“ znacích. Úrovně jdou za sebou, oddělené prázdným řádkem. Načítají `NactiVsechnyLevely` a `NactiLevel`.

* `ikonky.png` – vodorovný pruh čtvercových ikonek vedle sebe; výška obrázku určuje velikost jednoho čtverečku. Pořadí ikonek: podlaha, jídlo, power-up, zeď, zavřený východ, otevřený východ, tunel, křeček, příšera, příšera při úprku. Načítá `NactiIkonky`.

* `uvod.png`, `vyhra.png`, `prohra.png` – celoobrazovkové obrázky (nepovinné).

Ovládání je klávesnicí (šipky) a myší nebo Enterem (start a koncové obrazovky), viz uživatelská dokumentace.

### Výstup

Výstupem je herní okno:

* Celá mapa se vykreslí roztažená přes okno (`VykresliSe`). Statické dlaždice tvoří podklad, přes ně se dokreslí příšery a křeček. Kreslí se přes skrytou bitmapu, takže obraz nebliká.

* Vlevo nahoře je popisek s číslem a názvem úrovně, počtem životů a zbývajícím jídlem; plocha okolo bludiště má barvu podle úrovně.

* Podle stavu hry se zobrazuje úvodní, výherní nebo prohrávací obrazovka.