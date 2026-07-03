# DECKHAND - transformacja z bazy STERNIK: jasny motyw + angielskie stringi.
# Uruchamiac z katalogu deckhand\app. Po transformacji: dotnet build + grep ogonkow.
$f = Join-Path $PSScriptRoot 'Program.cs'
$s = Get-Content $f -Raw -Encoding UTF8

# --- motyw: ciemny -> jasny "paper & ink", akcent palony pomaranczowy ---
$colors = [ordered]@{
  '#0B0C0E' = '#F6F5F1';   # tlo -> papier
  '#14161A' = '#FFFFFF';   # panel -> biel
  '#0F1114' = '#ECEAE3';   # panel2/naglowki -> cieply szary
  '#23262C' = '#D9D5CB';   # linie
  '#191C21' = '#E6E2D8';   # separatory wierszy
  '#16191E' = '#EFEDE6';   # hover
  '#1A2129' = '#EDE4D3';   # selected
  '#15181C' = '#E6E2D8';
  '#E8EAED' = '#201E1A';   # tekst -> atrament
  '#8B919A' = '#6E695F';   # muted
  '#565B63' = '#9B958A';   # dim
  '#4CC2FF' = '#D9480F';   # akcent -> palony pomaranczowy
  '#7AD2FF' = '#F76707';   # akcent hover
  '#2B2F36' = '#C7C2B6';   # obramowania przyciskow
  '#1C1F24' = '#EFEDE6';   # hover przyciskow
  '#3A3F47' = '#ABA598';
  '#3AD07A' = '#2B8A3E';   # zielony
  '#F2B84B' = '#E8590C';   # bursztyn -> pomarancz
  '#E86A6A' = '#C92A2A';   # czerwony
}
foreach ($k in $colors.Keys) { $s = $s.Replace($k, $colors[$k]) }
# AccentButton: ciemny tekst na akcencie -> bialy
$s = $s.Replace("<Setter Property='Foreground' Value='#F6F5F1'/>", "<Setter Property='Foreground' Value='#FFFFFF'/>")

# --- marka ---
$s = $s.Replace('namespace Sternik', 'namespace Deckhand')
$s = $s.Replace("Title='STERNIK'", "Title='DECKHAND'")
$s = $s.Replace("Text='STERNIK'", "Text='DECKHAND'")
$s = $s.Replace("Text='2.4'", "Text='1.0'")
$s = $s.Replace("Text='WINDOWS POD KONTROLĄ'", "Text='KEEP YOUR WINDOWS SHIPSHAPE'")
$s = $s.Replace('STERNIK 2.4 gotowy. Sterowniki: Microsoft Update (WHQL). Aplikacje i zestaw startowy: winget. Plus czyszczenie, autostart i narzędzia.', 'DECKHAND 1.0 ready. Drivers: Microsoft Update (WHQL). Apps and starter pack: winget. Plus cleanup, startup and toolbox.')
$s = $s.Replace('https://promptowy.com/sternik/', 'https://promptowy.com/deckhand/')

# --- naglowek pliku ---
$s = $s.Replace('//  STERNIK 1.1 - sterowniki i aplikacje pod kontrola', '//  DECKHAND - keep your Windows shipshape')
$s = $s.Replace('//  Darmowy aktualizator dla Windows 10/11.', '//  Free Windows 10/11 maintenance suite.')
$s = $s.Replace('//  Sterowniki: wylacznie oficjalny katalog Microsoft Update (WHQL).', '//  Drivers: official Microsoft Update catalog only (WHQL).')
$s = $s.Replace('//  Aplikacje:  wylacznie oficjalne repozytorium winget (Microsoft).', '//  Apps: official Microsoft winget repository only.')
$s = $s.Replace('//  Zero reklam. Zero telemetrii. Kod jawny: https://promptowy.com/deckhand/', '//  No ads. No telemetry. Full source: https://promptowy.com/deckhand/')

# --- przyciski i zakladki ---
$s = $s.Replace("Content='SKANUJ SYSTEM'", "Content='SCAN SYSTEM'")
$s = $s.Replace("Content='SPRAWDŹ AKTUALIZACJE'", "Content='CHECK FOR UPDATES'")
$s = $s.Replace("Content='INSTALUJ ZAZNACZONE'", "Content='INSTALL SELECTED'")
$s = $s.Replace("Content='KOPIA STEROWNIKÓW'", "Content='BACK UP DRIVERS'")
$s = $s.Replace("Content='Punkt przywracania przed instalacją'", "Content='Create restore point before installing'")
$s = $s.Replace("Text='ZAINSTALOWANE'", "Text='INSTALLED'")
$s = $s.Replace("Text='STEROWNIKI'", "Text='DRIVERS'")
$s = $s.Replace("Text='APLIKACJE'", "Text='APPS'")
$s = $s.Replace("Text='CZYSZCZENIE'", "Text='CLEANUP'")
$s = $s.Replace("Text='AUTOSTART'", "Text='STARTUP'")
$s = $s.Replace("Text='NARZĘDZIA'", "Text='TOOLBOX'")
$s = $s.Replace("Text='ZESTAW STARTOWY'", "Text='STARTER PACK'")
$s = $s.Replace('"ZAINSTALOWANE (" + _allDrivers.Count + ")"', '"INSTALLED (" + _allDrivers.Count + ")"')
$s = $s.Replace('"STEROWNIKI (" + _updateRows.Count + ")"', '"DRIVERS (" + _updateRows.Count + ")"')
$s = $s.Replace('"APLIKACJE (" + _appRows.Count + ")"', '"APPS (" + _appRows.Count + ")"')
$s = $s.Replace('"CZYSZCZENIE (" + FmtSize(rows.Sum(r => r.Bytes)) + ")"', '"CLEANUP (" + FmtSize(rows.Sum(r => r.Bytes)) + ")"')
$s = $s.Replace('"AUTOSTART (" + rows.Count + ")"', '"STARTUP (" + rows.Count + ")"')
$s = $s.Replace('"ZESTAW STARTOWY (" + cnt + "/" + PackApps.Count + ")"', '"STARTER PACK (" + cnt + "/" + PackApps.Count + ")"')
$s = $s.Replace('" sterowników • "', '" drivers • "')
$s = $s.Replace('" sterowników do aktualizacji • "', '" driver updates • "')
$s = $s.Replace('" aplikacji do aktualizacji"', '" app updates"')

# --- kolumny ---
$s = $s.Replace("Header='URZĄDZENIE'", "Header='DEVICE'")
$s = $s.Replace("Header='KLASA'", "Header='CLASS'")
$s = $s.Replace("Header='PRODUCENT'", "Header='VENDOR'")
$s = $s.Replace("Header='WERSJA'", "Header='VERSION'")
$s = $s.Replace("Header='DATA'", "Header='DATE'")
$s = $s.Replace("Header='WIEK'", "Header='AGE'")
$s = $s.Replace("Header='STEROWNIK'", "Header='DRIVER'")
$s = $s.Replace("Header='ROZMIAR'", "Header='SIZE'")
$s = $s.Replace("Header='ID PAKIETU'", "Header='PACKAGE ID'")
$s = $s.Replace("Header='OBECNA'", "Header='CURRENT'")
$s = $s.Replace("Header='DOSTĘPNA'", "Header='AVAILABLE'")
$s = $s.Replace("Header='ŹRÓDŁO'", "Header='SOURCE'")
$s = $s.Replace("Header='KATEGORIA'", "Header='CATEGORY'")
$s = $s.Replace("Header='CO DOKŁADNIE'", "Header='WHAT EXACTLY'")
$s = $s.Replace("Header='PLIKÓW'", "Header='FILES'")
$s = $s.Replace("Header='WPIS'", "Header='ENTRY'")
$s = $s.Replace("Header='POLECENIE'", "Header='COMMAND'")
$s = $s.Replace("Header='STAN'", "Header='STATE'")
$s = $s.Replace("Header='NARZĘDZIE'", "Header='TOOL'")
$s = $s.Replace("Header='CO ROBI'", "Header='WHAT IT DOES'")
$s = $s.Replace("Header='DOKŁADNE POLECENIE'", "Header='EXACT COMMAND'")
$s = $s.Replace("Header='APLIKACJA'", "Header='APP'")
$s = $s.Replace("Header='OPIS'", "Header='DESCRIPTION'")

# --- przyciski w zakladkach ---
$s = $s.Replace("Content='ZAZNACZ WSZYSTKO'", "Content='SELECT ALL'")
$s = $s.Replace("Content='ODZNACZ'", "Content='CLEAR'")
$s = $s.Replace("Content='PRZELICZ'", "Content='RECALCULATE'")
$s = $s.Replace("Content='WYCZYŚĆ ZAZNACZONE'", "Content='CLEAN SELECTED'")
$s = $s.Replace("Content='WYŁĄCZ'", "Content='DISABLE'")
$s = $s.Replace("Content='POKAŻ PLIK'", "Content='SHOW FILE'")
$s = $s.Replace("Content='ODŚWIEŻ'", "Content='REFRESH'")
$s = $s.Replace("Content='URUCHOM'", "Content='RUN'")
$s = $s.Replace("Content='ZAINSTALUJ ZAZNACZONE'", "Content='INSTALL SELECTED'")
$s = $s.Replace("Content='STRONY PRODUCENTÓW'", "Content='VENDOR PAGES'")
$s = $s.Replace('"WŁĄCZ" : "WYŁĄCZ"', '"ENABLE" : "DISABLE"')
$s = $s.Replace('"WŁĄCZONY" : "WYŁĄCZONY"', '"ENABLED" : "DISABLED"')

# --- notki w zakladkach ---
$s = $s.Replace("Text='Usuwane są wyłącznie pliki tymczasowe i pamięci podręczne. Bez rejestru - jego &quot;czyszczenie&quot; to marketing, nie konserwacja.'", "Text='Only temporary files and caches are removed. No registry cleaning - that&quot;s marketing, not maintenance.'")
$s = $s.Replace("Text='Wyłączanie jest odwracalne - ten sam mechanizm, którego używa Menedżer zadań. Nic nie jest kasowane.'", "Text='Disabling is fully reversible - the same mechanism Task Manager uses. Nothing gets deleted.'")
$s = $s.Replace("Text='Każde narzędzie pokazuje dokładne polecenie, które wykonuje - zero magii. Wynik trafia do dziennika poniżej.'", "Text='Every tool shows the exact command it runs - no magic. Output goes to the log below.'")
$s = $s.Replace("Text='Polecane darmowe aplikacje na świeży Windows - hurtowa instalacja przez winget, po cichu, bez kreatorów i toolbarów.'", "Text='Recommended free apps for a fresh Windows - bulk silent install via winget, no wizards, no toolbars.'")
$s = $s.Replace("ToolTip='Filtruj po nazwie, klasie lub producencie'", "ToolTip='Filter by name, class or vendor'")
$s = $s.Replace("ToolTip='Oficjalne strony ze sterownikami wykrytego sprzętu (GPU, procesor, płyta główna)'", "ToolTip='Official driver pages for your detected hardware (GPU, CPU, motherboard)'")
$s = $s.Replace("Text='STEROWNIKI AKTUALNE'", "Text='DRIVERS UP TO DATE'")
$s = $s.Replace("Text='Microsoft Update nie ma nowszych sterowników dla tego sprzętu.'", "Text='Microsoft Update has no newer drivers for this hardware.'")
$s = $s.Replace("Text='ŹRÓDŁA: MICROSOFT UPDATE (WHQL) + WINGET &#8226; ZERO REKLAM &#8226; ZERO TELEMETRII &#8226; KOD JAWNY'", "Text='SOURCES: MICROSOFT UPDATE (WHQL) + WINGET &#8226; NO ADS &#8226; NO TELEMETRY &#8226; OPEN SOURCE CODE'")
$s = $s.Replace("Text='Gotowy.'", "Text='Ready.'")

# --- statusy/logi ---
$s = $s.Replace('SetStatus("Gotowy.")', 'SetStatus("Ready.")')
$s = $s.Replace('"Skanuję zainstalowane sterowniki..."', '"Scanning installed drivers..."')
$s = $s.Replace('"Skan zakończony: " + (rows.Count - problems) + " sterowników."', '"Scan finished: " + (rows.Count - problems) + " drivers."')
$s = $s.Replace('"UWAGA: " + problems + " urządzeń z problemami (na górze listy) - kliknij SPRAWDŹ AKTUALIZACJE, Microsoft Update często ma dla nich sterowniki."', '"NOTE: " + problems + " devices with problems (top of the list) - click CHECK FOR UPDATES, Microsoft Update often has drivers for them."')
$s = $s.Replace('"BŁĄD skanu: "', '"Scan ERROR: "')
$s = $s.Replace('"Sprawdzam sterowniki (Microsoft Update) i aplikacje (winget) równolegle..."', '"Checking drivers (Microsoft Update) and apps (winget) in parallel..."')
$s = $s.Replace('"Przeszukuję katalog Microsoft Update - to może potrwać kilka minut..."', '"Searching the Microsoft Update catalog - this can take a few minutes..."')
$s = $s.Replace('"Sterowniki do aktualizacji: " + rows.Count + "."', '"Driver updates available: " + rows.Count + "."')
$s = $s.Replace('"BŁĄD Microsoft Update: "', '"Microsoft Update ERROR: "')
$s = $s.Replace('"Pytam winget o aktualizacje aplikacji..."', '"Asking winget for app updates..."')
$s = $s.Replace('"Aplikacje do aktualizacji: " + rows.Count + "."', '"App updates available: " + rows.Count + "."')
$s = $s.Replace('"winget jest niedostępny na tym komputerze - zakładka APLIKACJE nie zadziała."', '"winget is not available on this machine - the APPS tab will not work."')
$s = $s.Replace('"Rozwiązanie: zainstaluj darmowy \"Instalator aplikacji\" (App Installer) z Microsoft Store i uruchom STERNIK ponownie."', '"Fix: install the free \"App Installer\" from the Microsoft Store and restart DECKHAND."')
$s = $s.Replace('"BŁĄD winget: "', '"winget ERROR: "')
$s = $s.Replace('"Zaznacz przynajmniej jedną pozycję na zakładce STEROWNIKI lub APLIKACJE."', '"Select at least one item on the DRIVERS or APPS tab."')
$s = $s.Replace('"Sterowniki (" + drv.Count + "):"', '"Drivers (" + drv.Count + "):"')
$s = $s.Replace('"Aplikacje (" + apps.Count + "):"', '"Apps (" + apps.Count + "):"')
$s = $s.Replace('"Źródła: katalog Microsoft Update oraz repozytorium winget."', '"Sources: the Microsoft Update catalog and the winget repository."')
$s = $s.Replace('"STERNIK - potwierdzenie"', '"DECKHAND - confirm"')
$s = $s.Replace('"STERNIK"', '"DECKHAND"')
$s = $s.Replace('"Przygotowuję instalację..."', '"Preparing installation..."')
$s = $s.Replace('"Sterowniki: " + res.Item1 + " OK, " + res.Item2 + " błędów."', '"Drivers: " + res.Item1 + " OK, " + res.Item2 + " failed."')
$s = $s.Replace('"Aktualizuję: " + a.Name + " (" + (ok + fail + 1) + "/" + apps.Count + ")..."', '"Updating: " + a.Name + " (" + (ok + fail + 1) + "/" + apps.Count + ")..."')
$s = $s.Replace('"Aplikacje: " + ok + " OK, " + fail + " błędów."', '"Apps: " + ok + " OK, " + fail + " failed."')
$s = $s.Replace('"BŁĄD instalacji: "', '"Install ERROR: "')
$s = $s.Replace('"Instalacja sterowników wymaga ponownego uruchomienia komputera. Uruchomić ponownie teraz?"', '"Driver installation requires a restart. Restart now?"')
$s = $s.Replace('"/r /t 15 /c \"STERNIK: restart po instalacji sterowników\""', '"/r /t 15 /c \"DECKHAND: restart after driver installation\""')
$s = $s.Replace('"Restart odłożony - pamiętaj o nim."', '"Restart postponed - do not forget about it."')
$s = $s.Replace('"Wybierz folder na kopię zapasową wszystkich sterowników"', '"Choose a folder for the full driver backup"')
$s = $s.Replace('"STERNIK-kopia-"', '"DECKHAND-backup-"')
$s = $s.Replace('"Eksportuję wszystkie sterowniki (pnputil)..."', '"Exporting all drivers (pnputil)..."')
$s = $s.Replace('"Kopia zapasowa do: " + folder', '"Backing up to: " + folder')
$s = $s.Replace('"Kopia zapasowa: " + count + " sterowników w " + folder', '"Backup done: " + count + " drivers in " + folder')
$s = $s.Replace('"BŁĄD kopii: "', '"Backup ERROR: "')
$s = $s.Replace('" roku"', '" yrs"')

# --- czyszczenie ---
$s = $s.Replace('"Przeliczam, co można bezpiecznie wyczyścić..."', '"Calculating what can be safely cleaned..."')
$s = $s.Replace('"Do wyczyszczenia (wszystkie kategorie): " + FmtSize(rows.Sum(r => r.Bytes)) + "."', '"Cleanable (all categories): " + FmtSize(rows.Sum(r => r.Bytes)) + "."')
$s = $s.Replace('"BŁĄD przeliczania: "', '"Calculation ERROR: "')
$s = $s.Replace('"Zaznacz przynajmniej jedną kategorię."', '"Select at least one category."')
$s = $s.Replace('"Wyczyścić poniższe kategorie?\n\n"', '"Clean the following categories?\n\n"')
$s = $s.Replace('"\n\nUsuwane są wyłącznie pliki tymczasowe i pamięci podręczne. Pliki zablokowane przez działające programy zostaną pominięte."', '"\n\nOnly temporary files and caches are removed. Files locked by running programs will be skipped."')
$s = $s.Replace('"Czyszczę..."', '"Cleaning..."')
$s = $s.Replace('"Wyczyszczono. Odzyskane miejsce: " + FmtSize(freed) + "."', '"Done. Space recovered: " + FmtSize(freed) + "."')
$s = $s.Replace('"BŁĄD czyszczenia: "', '"Cleanup ERROR: "')
$s = $s.Replace('"Pliki tymczasowe użytkownika"', '"User temporary files"')
$s = $s.Replace('"%TEMP% - śmieci po instalatorach i programach"', '"%TEMP% - leftovers from installers and programs"')
$s = $s.Replace('"Pliki tymczasowe systemu"', '"System temporary files"')
$s = $s.Replace('"Kosz"', '"Recycle Bin"')
$s = $s.Replace('"Opróżnienie kosza - usunięte pliki znikną bezpowrotnie"', '"Emptying the bin - deleted files are gone for good"')
$s = $s.Replace('"Pobrane pakiety Windows Update"', '"Downloaded Windows Update packages"')
$s = $s.Replace('"Zainstalowane już paczki aktualizacji - system pobierze ponownie w razie potrzeby"', '"Already-installed update packages - Windows re-downloads them if needed"')
$s = $s.Replace('"Miniatury Eksploratora"', '"Explorer thumbnails"')
$s = $s.Replace('"Pamięć podręczna miniatur - odbuduje się sama"', '"Thumbnail cache - rebuilds itself"')
$s = $s.Replace('"Pamięć podręczna przeglądarek"', '"Browser caches"')
$s = $s.Replace('"Chrome / Edge / Firefox - tylko cache; hasła, historia i zakładki NIE są ruszane"', '"Chrome / Edge / Firefox - cache only; passwords, history and bookmarks are NOT touched"')
$s = $s.Replace('"Czyszczę pliki tymczasowe użytkownika..."', '"Cleaning user temporary files..."')
$s = $s.Replace('"Czyszczę pliki tymczasowe systemu..."', '"Cleaning system temporary files..."')
$s = $s.Replace('"Czyszczę pobrane pakiety Windows Update..."', '"Cleaning downloaded Windows Update packages..."')
$s = $s.Replace('"Czyszczę miniatury..."', '"Cleaning thumbnails..."')
$s = $s.Replace('"Czyszczę pamięć podręczną przeglądarek..."', '"Cleaning browser caches..."')
$s = $s.Replace('"Opróżniam kosz..."', '"Emptying the Recycle Bin..."')

# --- autostart ---
$s = $s.Replace('"Zbieram wpisy autostartu..."', '"Collecting startup entries..."')
$s = $s.Replace('"Autostart: " + rows.Count + " wpisów (rejestr, foldery, zaplanowane zadania; bez wbudowanych zadań Microsoftu)."', '"Startup: " + rows.Count + " entries (registry, folders, scheduled tasks; built-in Microsoft tasks excluded)."')
$s = $s.Replace('"BŁĄD autostartu: "', '"Startup ERROR: "')
$s = $s.Replace('"Zaznacz wpis na liście."', '"Select an entry on the list."')
$s = $s.Replace('"Włączam: " : "Wyłączam: "', '"Enabling: " : "Disabling: "')
$s = $s.Replace('("Włączono: " : "Wyłączono: ")', '("Enabled: " : "Disabled: ")')
$s = $s.Replace('(target ? "Włączam: " : "Wyłączam: ")', '(target ? "Enabling: " : "Disabling: ")')
$s = $s.Replace('(target ? "Włączono: " : "Wyłączono: ") + r.Name + " (odwracalne - ten sam mechanizm co w Menedżerze zadań)."', '(target ? "Enabled: " : "Disabled: ") + r.Name + " (reversible - the same mechanism Task Manager uses)."')
$s = $s.Replace('"BŁĄD przełączania: "', '"Toggle ERROR: "')
$s = $s.Replace('"Nie udało się ustalić lokalizacji pliku dla: "', '"Could not resolve the file location for: "')
$s = $s.Replace('"BŁĄD otwierania: "', '"Open ERROR: "')
$s = $s.Replace('"Rejestr (użytkownik)"', '"Registry (user)"')
$s = $s.Replace('"Rejestr (komputer)"', '"Registry (machine)"')
$s = $s.Replace('"Rejestr (komputer, 32-bit)"', '"Registry (machine, 32-bit)"')
$s = $s.Replace('"Folder Autostart (użytkownik)"', '"Startup folder (user)"')
$s = $s.Replace('"Folder Autostart (wspólny)"', '"Startup folder (common)"')
$s = $s.Replace('"Harmonogram zadań"', '"Task Scheduler"')
$s = $s.Replace('"Nieznane urządzenie"', '"Unknown device"')
$s = $s.Replace('"źle skonfigurowane (kod 1)"', '"misconfigured (code 1)"')
$s = $s.Replace('"nie daje się uruchomić (kod 10)"', '"cannot start (code 10)"')
$s = $s.Replace('"konflikt zasobów (kod 12)"', '"resource conflict (code 12)"')
$s = $s.Replace('"BRAK STEROWNIKA (kod 28)"', '"NO DRIVER (code 28)"')
$s = $s.Replace('"działa nieprawidłowo (kod 31)"', '"not working properly (code 31)"')
$s = $s.Replace('"zgłosiło awarię (kod 43)"', '"reported a failure (code 43)"')
$s = $s.Replace('"problem (kod " + code + ")"', '"problem (code " + code + ")"')
$s = $s.Replace('"STERNIK - przed instalacją sterowników"', '"DECKHAND - before driver installation"')
$s = $s.Replace('"Tworzę punkt przywracania systemu..."', '"Creating a system restore point..."')
$s = $s.Replace('"Punkt przywracania utworzony."', '"Restore point created."')
$s = $s.Replace('"UWAGA: punkt przywracania nieudany: "', '"WARNING: restore point failed: "')
$s = $s.Replace('"Pobieram listę wybranych sterowników..."', '"Fetching the selected drivers..."')
$s = $s.Replace('"Nie odnaleziono wybranych aktualizacji (mogły zostać już zainstalowane)."', '"Selected updates not found (they may have been installed already)."')
$s = $s.Replace('"Pobieram " + (int)coll.Count + " szt. z serwerów Microsoft..."', '"Downloading " + (int)coll.Count + " packages from Microsoft servers..."')
$s = $s.Replace('"Pobrano " + (int)coll.Count + " pakietów."', '"Downloaded " + (int)coll.Count + " packages."')
$s = $s.Replace('"Instaluję sterowniki..."', '"Installing drivers..."')
$s = $s.Replace('"BŁĄD (kod " + rc + "): "', '"FAILED (code " + rc + "): "')
$s = $s.Replace('"Katalog: pełny Microsoft Update (nie tylko Windows Update)."', '"Catalog: full Microsoft Update (not just Windows Update)."')
$s = $s.Replace('"Katalog: Windows Update (opt-in do Microsoft Update nieudany)."', '"Catalog: Windows Update (Microsoft Update opt-in failed)."')

# --- winget/pakiety ---
$s = $s.Replace('"POMINIĘTO (niepoprawne id pakietu): "', '"SKIPPED (invalid package id): "')
$s = $s.Replace('"POMINIĘTO (niepoprawne id): "', '"SKIPPED (invalid id): "')
$s = $s.Replace('"winget: aktualizuję "', '"winget: updating "')
$s = $s.Replace('"winget: instaluję "', '"winget: installing "')
$s = $s.Replace('"BŁĄD (kod " + code + "): "', '"FAILED (code " + code + "): "')
$s = $s.Replace('"Sprawdzam, co jest już zainstalowane (winget list)..."', '"Checking what is already installed (winget list)..."')
$s = $s.Replace('"ZAINSTALOWANA"', '"INSTALLED"')
$s = $s.Replace('"Zestaw startowy: " + cnt + " z " + PackApps.Count + " polecanych aplikacji już zainstalowane."', '"Starter pack: " + cnt + " of " + PackApps.Count + " recommended apps already installed."')
$s = $s.Replace('"winget jest niedostępny - zestaw startowy wymaga \"Instalatora aplikacji\" z Microsoft Store."', '"winget is not available - the starter pack needs the \"App Installer\" from the Microsoft Store."')
$s = $s.Replace('"BŁĄD zestawu: "', '"Starter pack ERROR: "')
$s = $s.Replace('"Zaznacz przynajmniej jedną aplikację, której jeszcze nie masz."', '"Select at least one app you do not have yet."')
$s = $s.Replace('"Zainstalować " + sel.Count + " aplikacji?\n\n"', '"Install " + sel.Count + " apps?\n\n"')
$s = $s.Replace('"\n\nInstalatory pobierze winget z oficjalnego repozytorium Microsoftu, weryfikując sumę kontrolną każdego z nich."', '"\n\nInstallers come from the official Microsoft winget repository, each verified against its checksum."')
$s = $s.Replace('"Instaluję zestaw..."', '"Installing the pack..."')
$s = $s.Replace('"Instaluję: " + p.Name + " (" + (ok + fail + 1) + "/" + sel.Count + ")..."', '"Installing: " + p.Name + " (" + (ok + fail + 1) + "/" + sel.Count + ")..."')
$s = $s.Replace('"Zestaw startowy: " + ok + " zainstalowanych, " + fail + " błędów."', '"Starter pack: " + ok + " installed, " + fail + " failed."')

Set-Content $f -Value $s -Encoding UTF8 -NoNewline
Write-Output "Transformacja czesc 1/2 zapisana ($((Get-Item $f).Length) B)"
