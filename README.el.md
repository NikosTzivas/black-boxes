<div align="center">

<img src="docs/assets/icon.png" width="120" alt="Black Boxes icon">

# Black Boxes

**Κρύψε ό,τι είναι ιδιωτικό στην οθόνη σου — σε καφέ, τρένα και κοινόχρηστους χώρους.**

macOS · Windows · Linux (X11)

Σχεδίασε μαύρα κουτιά πάνω στην οθόνη, αποθήκευσέ τα ως templates και άφησε το Black Boxes να τα δείχνει μόνο στη σωστή εφαρμογή, καρτέλα και desktop.

[![Build](https://github.com/NikosTzivas/black-boxes/actions/workflows/build.yml/badge.svg)](https://github.com/NikosTzivas/black-boxes/actions/workflows/build.yml)
![Platform](https://img.shields.io/badge/macOS%20%C2%B7%20Windows%20%C2%B7%20Linux-black)
![Swift](https://img.shields.io/badge/Swift-F05138?logo=swift&logoColor=white)
![C#](https://img.shields.io/badge/C%23-512BD4?logo=dotnet&logoColor=white)
![Python](https://img.shields.io/badge/Python-3776AB?logo=python&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-E05C99)
![Status](https://img.shields.io/badge/status-early%20beta-orange)

[English](README.md) · **Ελληνικά**

<img src="docs/assets/banner.png" alt="Black Boxes banner" width="720">

</div>

---

## Γιατί

Δουλεύεις με το laptop σε δημόσιο χώρο. Ένα API key σε ένα terminal, το υπόλοιπο του λογαριασμού σε μια καρτέλα, μια ιδιωτική συνομιλία στη γωνία: όποιος κάθεται πίσω σου μπορεί να τα διαβάσει. Τα φίλτρα απορρήτου βοηθούν, αλλά δεν κρύβουν *μόνο το κομμάτι που σε νοιάζει*.

Το Black Boxes βάζει αδιαφανή κουτιά ακριβώς σε αυτά τα σημεία και θυμάται **πού** ανήκουν, ώστε να μη σε ενοχλούν πουθενά αλλού.

## Χαρακτηριστικά

| | |
|---|---|
| ⬛ **Σχεδίαση κουτιών** | Σύρε για να σχεδιάσεις, μετακίνησε, άλλαξε μέγεθος και διέγραψε κουτιά σε κάθε οθόνη. |
| 💾 **Templates** | Αποθήκευσε σύνολα κουτιών με όνομα και άνοιξέ τα ή κλείσε τα. |
| 🧭 **Ξέρει πού βρίσκεσαι** | Ένα template φαίνεται μόνο στην **εφαρμογή**, **καρτέλα** (τίτλος) και **desktop (Space)** όπου το έφτιαξες. |
| 🔎 **Αυτόματη απόκρυψη λέξεων** *(πειραματικό, macOS + Windows)* | Γράψε λέξεις όπως `password, token`. Το Black Boxes τις βρίσκει με OCR και τις κρύβει μέχρι το τέλος της γραμμής. |
| 🫥 **Διαπερατό** | Τα κουτιά δεν μπλοκάρουν ποντίκι ή πληκτρολόγιο. |
| 🪟 **Μικρό πάνελ ελέγχου** | Ένα μικρό ροζ παράθυρο που μαζεύει σε pill. Φαίνεται μόνο όσο η εφαρμογή είναι ενεργή. |
| 🌍 **Ελληνικό και αγγλικό UI** | Ακολουθεί τη γλώσσα του συστήματος. |
| 💻 **Τρεις πλατφόρμες** | Native εφαρμογή για καθεμία: Swift (macOS), C# / WPF (Windows), Python / GTK (Linux). |

## Εγκατάσταση

Δεν υπάρχουν ακόμα υπογεγραμμένες εκδόσεις. Κατέβασε build από τη σελίδα
[Releases](https://github.com/NikosTzivas/black-boxes/releases) όταν υπάρχει, ή κάνε build από τον κώδικα.

### macOS (14 ή νεότερο)

```bash
xcode-select --install        # μία φορά, αν δεν έχεις developer tools
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes
make run                      # φτιάχνει το build/BlackBoxes.app και το ανοίγει
```

Το macOS ζητά δύο άδειες. Η εφαρμογή δουλεύει και χωρίς αυτές, αλλά με λιγότερη ακρίβεια:

| Άδεια | Για τι χρησιμοποιείται | Απαραίτητη |
|---|---|---|
| **Accessibility** | Διαβάζει την ενεργή εφαρμογή και τον τίτλο καρτέλας, ώστε τα κουτιά να ακολουθούν τη σωστή καρτέλα. | Συνιστάται |
| **Screen Recording** | Παίρνει screenshot για να βρει λέξεις με OCR. Η εικόνα μένει στη μνήμη και ποτέ δεν αποθηκεύεται ή στέλνεται. | Μόνο για απόκρυψη λέξεων |

Μετά από νέο build το macOS μπορεί να θεωρήσει την εφαρμογή «καινούργια». Αν το πάνελ δείχνει προειδοποίηση ενώ η άδεια είναι ενεργή, αφαίρεσε την εγγραφή στις *Ρυθμίσεις συστήματος → Απόρρητο και ασφάλεια* και πρόσθεσέ την ξανά.

### Windows (10 έκδοση 2004 ή νεότερο, 11)

Χρειάζεται το [.NET 8 SDK](https://dotnet.microsoft.com/download):

```powershell
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes
dotnet run --project windows/BlackBoxes -c Release
```

Για ένα μόνο `BlackBoxes.exe` που δεν χρειάζεται εγκατεστημένο .NET:

```powershell
dotnet publish windows/BlackBoxes -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o dist
```

Δεν χρειάζονται ειδικές άδειες. Το πάνελ είναι κανονικό παράθυρο με εικονίδιο στο tray και το κλείσιμο το κρύβει στο tray.
Η απόκρυψη λέξεων χρησιμοποιεί το OCR των Windows, άρα πρέπει να είναι εγκατεστημένη μια γλώσσα OCR (συνήθως τα αγγλικά είναι).

### Linux (X11)

```bash
# 1. εξαρτήσεις
sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-3.0 python3-xlib   # Debian / Ubuntu
# sudo dnf install python3-gobject gtk3 python3-cairo python3-xlib         # Fedora
# sudo pacman -S python-gobject gtk3 python-cairo python-xlib              # Arch

# 2. εκκίνηση
git clone https://github.com/NikosTzivas/black-boxes.git
cd black-boxes/linux
./run.sh            # ή ./install.sh για να μπει στο μενού εφαρμογών
```

Η επεξεργασία κουτιών χρειάζεται window manager με compositing (GNOME, KDE, XFCE με compositing, Cinnamon, i3 + picom, …).

## Χρήση

1. Άνοιξε την εφαρμογή. Το ροζ πάνελ εμφανίζεται σε μια γωνία (σε Windows και Linux φαίνεται και στη γραμμή εργασιών).
2. Πάτα **Επεξεργασία κουτιών** και σύρε στην οθόνη για να σχεδιάσεις. Το `Delete` σβήνει το επιλεγμένο κουτί, το `Esc` τελειώνει.
3. Τα κουτιά αποθηκεύονται στο template και δένονται με την τρέχουσα εφαρμογή, καρτέλα και desktop.
4. Αν φύγεις, τα κουτιά εξαφανίζονται. Όταν γυρίσεις, επιστρέφουν.
5. Προαιρετικά (macOS και Windows): πρόσθεσε **λέξεις κλειδιά** σε ένα template για αυτόματη απόκρυψη κειμένου.

> **Συμβουλή:** αν ένα template σταματήσει να ταιριάζει (π.χ. ένα site άλλαξε τον τίτλο της καρτέλας), πάτα **Ξαναπιάσε** στις ρυθμίσεις του template.

## Πώς δουλεύει

```mermaid
flowchart LR
    CM["👁️ Context Monitor<br/><i>ποια εφαρμογή, καρτέλα και desktop είναι ενεργά</i>"]
    KS["🔎 Keyword Scanner<br/><i>το OCR βρίσκει τις λέξεις σου</i>"]
    ST[("🗂️ AppState<br/><i>templates · κουτιά · scopes</i>")]
    OV["🖥️ Overlay windows<br/><i>ένα ανά οθόνη · διαπερατά · πάνω από όλα</i>"]
    US["🙋 Εσύ: σχεδιάζεις και επεξεργάζεσαι κουτιά"]

    CM -- "① εφαρμογή · τίτλος · desktop" --> ST
    KS -- "② ορθογώνια λέξεων" --> ST
    US -- "draw · edit" --> ST
    ST -- "③ ποια κουτιά ταιριάζουν;" --> OV

    classDef watch fill:#e0f2fe,stroke:#0284c7,color:#0c4a6e
    classDef state fill:#fce7f3,stroke:#db2777,color:#831843
    classDef draw fill:#1f2937,stroke:#111827,color:#f9fafb
    classDef user fill:#f3f4f6,stroke:#9ca3af,color:#374151
    class CM,KS watch
    class ST state
    class OV draw
    class US user
```

Περισσότερα στο [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (στα αγγλικά).

## Περιορισμοί — διάβασέ τους

Το Black Boxes είναι **πρώιμο beta** και είναι ειλικρινές για το τι είναι:

**Όλες οι πλατφόρμες**
- **Προστατεύει από ανθρώπους που κοιτούν την οθόνη, όχι από λογισμικό.** **Δεν είναι όριο ασφαλείας.** Το αν οι καταγραφές περιέχουν τα κουτιά εξαρτάται από τον τρόπο καταγραφής (δες παρακάτω).
- **Μην βασίζεσαι μόνο σε αυτό** για κάτι που θα σε έβλαπτε πραγματικά αν φαινόταν.

**macOS** (αναπτύχθηκε και δοκιμάστηκε εδώ, Apple Silicon, macOS 14+)
- Η κοινή χρήση ή καταγραφή ολόκληρης της οθόνης δείχνει και τα κουτιά. Η καταγραφή *παραθύρου* ή *καρτέλας* (Zoom «share window», κοινή χρήση καρτέλας στο Chrome, OBS window capture) προσπερνά το overlay και μια εφαρμογή με άδεια Screen Recording μπορεί να καταγράψει παράθυρα ξεχωριστά.
- Η αναγνώριση desktop (Space) χρησιμοποιεί ιδιωτικό API που μπορεί να χαλάσει σε μελλοντικό macOS. Όταν αποτυγχάνει, το desktop θεωρείται άγνωστο.
- Το overlay είναι ένα παράθυρο για όλα τα desktops, άρα μετά από swipe μπορεί να υπάρξει μικρή καθυστέρηση μέχρι να ακολουθήσουν τα κουτιά.
- Ad-hoc υπογραφή, όχι notarized.

**Windows** (καινούργιο, γράφτηκε χωρίς πρόσβαση σε μηχάνημα Windows: περίμενε τραχιές άκρες)
- Τα κουτιά φαίνονται στην κοινή χρήση οθόνης και στις καταγραφές. Τα κουτιά της **απόκρυψης λέξεων** σχεδιάζονται σε παράθυρο *εξαιρεμένο από την καταγραφή* (αλλιώς το OCR δεν θα διάβαζε το κείμενο από κάτω), άρα **δεν** φαίνονται στις κοινόχρηστες οθόνες.
- Τα Windows δεν έχουν «εμφάνιση σε όλα τα desktops» για απλά παράθυρα, οπότε το overlay μεταφέρεται στο τρέχον εικονικό desktop όταν αλλάζεις. Μπορεί να υπάρξει μικρή καθυστέρηση.
- Παιχνίδια σε αποκλειστική πλήρη οθόνη και κάποιες προστατευμένες επιφάνειες βίντεο σχεδιάζονται πάνω ή γύρω από το overlay.
- Οι τίτλοι παραθύρων έρχονται από τη γραμμή τίτλου, άρα οι καρτέλες browser ταιριάζουν με τον τίτλο της ενεργής καρτέλας (π.χ. `Inbox - Mail - Google Chrome`).

**Linux** (καινούργιο, γράφτηκε χωρίς πρόσβαση σε Linux desktop: περίμενε τραχιές άκρες)
- Δουλεύει σε **X11**. Σε **Wayland** η εφαρμογή τρέχει μέσω XWayland και βλέπει μόνο παράθυρα X11 / XWayland. Τα native Wayland παράθυρα δεν αναγνωρίζονται και το overlay μπορεί να μην εμφανιστεί πάνω τους.
- **Δεν υπάρχει ακόμα απόκρυψη λέξεων.**
- Η επεξεργασία κουτιών χρειάζεται window manager με compositing.
- Κοινή χρήση οθόνης: τα κουτιά είναι κανονικά παράθυρα, άρα η καταγραφή ολόκληρης της οθόνης τα δείχνει, ενώ η καταγραφή παραθύρου όχι.

**Το OCR λέξεων (macOS και Windows) είναι πειραματικό.** Τρέχει κάθε 1–2 δευτερόλεπτα, άρα νέο κείμενο μπορεί να φανεί για λίγο. Δουλεύει καλύτερα σε αγγλικό κείμενο. Στο macOS ταιριάζει και μέσα σε λέξεις (το `key` βρίσκει και το `keyboard`).

## Roadmap

- [ ] Global hotkey για άμεση απόκρυψη όλων (panic button)
- [ ] Ένα overlay ανά desktop για να φύγει η καθυστέρηση στο swipe (macOS)
- [ ] Απόκρυψη λέξεων στο Linux
- [ ] Native υποστήριξη Wayland (layer-shell)
- [ ] Αναγνώριση καρτελών με βάση το URL
- [ ] Υπογεγραμμένες και notarized εκδόσεις
- [ ] Import / export templates

Ιδέες και pull requests είναι ευπρόσδεκτα, δες το [CONTRIBUTING.md](CONTRIBUTING.md).

## Δομή του project

```
Sources/BlackBoxes/     εφαρμογή macOS (Swift, AppKit + SwiftUI)
windows/BlackBoxes/     εφαρμογή Windows (C#, WPF)
linux/blackboxes/       εφαρμογή Linux (Python, GTK 3 + python-xlib)
docs/                   αρχιτεκτονική, assets
scripts/  Makefile      build για macOS
.github/workflows/      CI και για τις τρεις πλατφόρμες
```

Οι τρεις εφαρμογές έχουν τις ίδιες ιδέες και την ίδια διάταξη αρχείων (state, overlay, context monitor, panel) αλλά όχι κοινό κώδικα. Δες το [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (στα αγγλικά).

Τα templates σου αποθηκεύονται τοπικά και ποτέ δεν φεύγουν από τον υπολογιστή σου:

| | |
|---|---|
| macOS | `~/Library/Application Support/BlackBoxes/data-v2.json` |
| Windows | `%APPDATA%\BlackBoxes\data-v1.json` |
| Linux | `~/.config/blackboxes/data-v1.json` |

## Άδεια

[MIT](LICENSE) © 2026 Nikos Tzivas
