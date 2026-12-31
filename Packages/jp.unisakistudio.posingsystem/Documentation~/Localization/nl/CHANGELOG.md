# Wijzigingsgeschiedenis

## [3.3.8] - Unreleased

- In VR gaat de avatar bij het wisselen van houding niet meer even staan als een eerder gekozen pose niet meer in het menu staat, bijvoorbeeld nadat deze is uitgeschakeld.
- Als de bestemming van de gegenereerde bestanden niet kan worden bepaald, probeert de voorberekening ze niet meer met een leeg pad op te slaan of te verplaatsen.

## [3.3.7] - 2026-12-27

- In de desktopmodus gaat de avatar niet meer even staan bij een snelle overgang van hurken naar liggen.
- Een probleem waardoor de avatar bij bepaalde hoogtedrempels bleef hurken in plaats van te gaan liggen, is opgelost.
- Een fout bij het maken van een venster in Unity wordt nu herkend, zodat er geen nieuw dialoogvenster wordt geopend.
- Met Avatar Optimizer worden ongewijzigde poseminiaturen niet meer telkens opnieuw vastgelegd.
- Er is een probleem opgelost waardoor bij het opnieuw bijwerken van poseminiaturen niet-opgeslagen meshes, materialen of texturen van de avatar verloren konden gaan.
- Als je VRCFury versie 1.1559.0 tot en met 1.1561.0 samen met Avatar Optimizer gebruikt, verschijnt er nu een melding vóór de voorberekening of het bijwerken van de poseminiaturen. De melding waarschuwt dat de verwerking langer kan duren en legt uit hoe je VRCFury bijwerkt.

## [3.3.6] - 2026-12-23

- De automatische hoofdvergrendeling wordt nu opgeheven als je vanuit rugligging overeind komt, de automatische vergrendeling uitzet of aan de voorwaarden voor ontgrendeling bij het omrollen is voldaan. De handmatige vergrendeling blijft actief.
- De opgeslagen waarde van ‘Gebaren uit’ wordt bij het opstarten niet meer overschreven.
- Je avatar blijft niet meer liggen als je vanuit een diepe zithouding of een liggende houding opstaat en tegelijk de oorspronkelijke posekeuze wijzigt.
- Je avatar gaat niet meer even staan als je de selectie van een zittende of liggende pose opheft.
- In de desktopmodus zien jij en anderen nu dezelfde houding als je dicht bij de hoogtegrens zit.
- Als je een pose in buikligging kiest en ‘Hoofdhoogte negeren’ inschakelt, neemt je avatar niet meer eerst de standaardligpose aan.
- Als je op je rug ligt en springt terwijl je in een bepaalde richting zijwaarts beweegt, draai je niet meer onbedoeld op je buik.
- Als je houding met ‘Hoofdhoogte negeren’ is vergrendeld, kun je nu ook na het sluiten van de map via de snelkoppeling een pose deselecteren en opnieuw selecteren.
- Zolang je de grond raakt, wissel je direct tussen rugligging en buikligging zonder de standaardligpose aan te nemen als de andere pose al is geselecteerd wanneer je de huidige pose deselecteert.
- Een probleem opgelost waardoor voorinstellingen van een hulpmiddel binnen een avatarprefab soms ontbraken in een andere prefab of bij het verkeerde hulpmiddel verschenen.
- Een fout in de Inspector opgelost die kon optreden als het geselecteerde hulpmiddel werd verwijderd of niet meer beschikbaar was.

## [3.3.5] - 2026-12-18

- Als MA Parameters ontbreekt in een andere poseconfiguratie van dezelfde avatar, zie je nu vóór de voorberekening om welke configuratie het gaat.
- Als alle animatievelden voor de standaardposes leeg zijn, zie je nu vóór het genereren hoe je de verwijzingen naar de animaties kunt herstellen via ‘Instellingen controleren’.
- We hebben instructies en diagnostische gegevens toegevoegd voor het geval Unity geen venster kan openen tijdens het bijwerken van de poseminiaturen.

## [3.3.4] - 2026-12-17

- Je kunt een pose die je buiten de oorspronkelijke groep hebt geplaatst of gekopieerd nu selecteren zonder een extra submenu te openen. Open zoals voorheen het menu van de groep die je met ‘Hoofdhoogte negeren’ wilt vastzetten.
- We hebben de integraties met andere producten beëindigd en ‘Productintegraties’ uit het Unity-menu verwijderd.
- Als de animatie van een standaardpose ontbreekt, kun je de verwijzing nu herstellen via ‘Instellingen controleren’.

## [3.3.3] - 2026-12-14

- Unity loopt minder lang vast bij het opslaan of wijzigen van instellingen in scènes met veel oude gegenereerde bestanden. Bij een nieuwe voorberekening worden stappen met ongewijzigde invoer overgeslagen.
- Bij het dupliceren van een avatar of een mislukte opname gaan geen poseafbeeldingen meer verloren. Uitgeschakelde poses overschrijven geen andere afbeeldingen meer. Als het opslaan mislukt, worden de gegevens bij de volgende build opnieuw gegenereerd.
- Conflicterende vervangingen in Modular Avatar en de incompatibele Kawaii Sitting worden vooraf gedetecteerd. Bij afwijkende parametertypen verschijnt een waarschuwing met een herstelknop voor ondersteunde instellingen. PS036 toont de foutcodes en oorzaken die NDMF doorgeeft.

## [3.3.2] - 2026-12-04

- Automatische hoofdvergrendeling bij het omrollen en de menupositie van hernoemde poses of poses met dezelfde naam zijn hersteld. De importmeldingen en het opruimen na installatie zijn verbeterd.

## [3.3.1] - 2026-12-01

- Bij de instellingencontrole kun je Auto-Footsteps uitzetten of een voorberekening starten. Ontbrekende avatar- en menuverwijzingen, problemen met de instellingen voor omrollen en compilatiefouten worden vóór de build gemeld. Als de bron bekend is, wordt het externe hulpmiddel genoemd.

## [3.3.0] - 2026-11-30

- Het radiale menu bewerken en mappen maken

- Je kunt hetzelfde item in meerdere menu’s plaatsen. Sleep je het laatste exemplaar naar de prullenbak, dan wordt de bijbehorende functie uitgeschakeld. Schakel deze weer in op het tabblad met functies om het item terug te zetten.

## [3.2.1] - 2026-11-25

- Bij het genereren van omdraaibewegingen wordt de richting van de zijpose niet meer automatisch uitgelijnd. De oriëntatie uit de bronanimatie blijft behouden. Werk bestaande voorberekeningen bij.

- Voethoogte 8 → 0 bit, Vloerhoogte 8 → 0 bit, Omdraaien 10 → 1 bit. Elke client berekent de kanteling van het hoofd. Alleen de actieve stand van het omrollen wordt gesynchroniseerd. Na het ontgrendelen van de nek geldt de oorspronkelijke instelling weer.

- Probleem opgelost waarbij, wanneer Hoofd zichtbaar houden in Fotomodus was ingeschakeld, de aan/uit-schakelaars in het eigen menu van de avatar niet meer werkten en gezichtsuitdrukkingen die met handgebaren waren veranderd niet meer terugkeerden naar normaal. Het trad op bij avatars met Write Defaults ingeschakeld.
- Probleem opgelost waarbij alleen al het toevoegen van het posehulpmiddel ertoe kon leiden dat de aan/uit-schakelaars in het eigen menu van de avatar niet meer werkten of gezichtsuitdrukkingen niet meer terugkeerden naar normaal. Het trad op bij avatars waarin Write Defaults aan en uit door elkaar worden gebruikt.

## [3.2.0] - 2026-11-22

### Toegevoegd

- Inspector, bewerking, installatiedialogen, standaardposenamen en VRChat-menu’s in 30 talen.
- Eén taalkeuze voor Inspector en spelmenu; aanvankelijk de computertaal en daarna de laatste keuze voor dezelfde systeemgebruiker.
- README, geschiedenis en offline handleiding openen in de gekozen taal.
- 128 standaardnamen en functiebeschrijvingen afgestemd op bestaande termen.

### Wijzigingen

- Wanneer poses niet kunnen worden gegenereerd door een compilatiefout (PS050), noemt de melding nu het gereedschap waarin de fout optreedt. De fouten worden ook getoond direct na het herstarten van Unity en wanneer de weergave van de Console is gefilterd.
- Het bijwerken van de voorberekening duurt korter. Hoe meer poses ‘Omdraaien’ gebruiken, hoe groter het effect.
- Wanneer een functiebeschrijving in het Japans of Chinees wordt afgebroken, begint een regel niet meer met een punt of komma.
- Wanneer de poseminiaturen niet kunnen worden bijgewerkt door een fout in een ander gereedschap (PS036), noemt de melding nu het gereedschap waarin de fout optreedt en toont ze de fout.
- Probleem opgelost waarbij een voorberekening die al actueel was na elke herstart van Unity opnieuw om bijwerken kon vragen. Dit gebeurde wanneer 'Oorspronkelijke staande, hurkende en buikposes gebruiken' was ingeschakeld voor een avatar met een eigen Controller in de Base-laag.
- Hersteld dat kleding en haar met MA Merge Armature op hun oorspronkelijke plek bleven bij het bewerken of vooraf bekijken van poses. Ze volgen nu de voorbeeldpose met behoud van de instellingen en plaatsing van de oorspronkelijke avatar.
- Hersteld dat bij avatars met een gewijzigde totale schaal of met MA Floor Adjuster de hoofdpositie verschoven was in poses op de rug en vergelijkbare poses, waardoor de benen in VRChat volledig gestrekt konden raken. Hetzelfde gebeurde bij poses die in animatieaanpassing waren gewijzigd en bij sommige eigen poses.
- Probleem opgelost waarbij in projecten met een Modular Avatar-versie ouder dan 1.17.0 de scripts van Unisaki Posing System een compilatiefout (CS1061) gaven, waardoor de posegereedschappen niet meer konden worden gebruikt.
- Probleem opgelost waarbij, als de hoofdpositie van een pose met Omdraaien niet kon worden gemeten, ‘De RootT-verplaatsing voor hoofdcentrering bij het omdraaien kon niet worden gemeten’ verscheen en de voorberekening of de avatarbuild stopte. Zulke poses gaan nu door zonder correctie van de hoofdpositie, en de Console toont een waarschuwing.
- Probleem opgelost waarbij, als je je liggend met een sprong omdraaide en direct daarna opstond voordat je landde, de avatar in de liggende pose bleef terwijl je stond. Dat herstelde pas wanneer je weer ging liggen. Gebruik je voorberekening, klik dan op Voorberekening bijwerken.
- Probleem opgelost waarbij, als je in een wereld maar een paar seconden op een stoel of iets dergelijks ging zitten en weer opstond, de benen niet meer de vorm van de pose aannamen totdat je naar een andere pose wisselde. Ook opgelost dat in desktop het gezichtspunt na het opstaan van een stoel niet meer bij de pose paste.
- Probleem opgelost waarbij 'Avatar terugzetten naar T-pose' ook de met de schaal of positie van botten aangepaste lichaamsbouw, en zelfs de positie, rotatie en schaal van de avatar zelf, terugzette naar de waarden van het oorspronkelijke model. Lichaamsbouw en plaatsing blijven nu zoals ze zijn; alleen de pose wordt teruggezet.

### Compatibiliteit

- Bestaande avataropties, eigen namen, assetverwijzingen, parameter-ID’s en licentieopslag behouden.
- De vermelde vereiste versies komen nu overeen met de versies waarvan de werking is bevestigd. Vereist zijn Modular Avatar 1.16.2 of hoger en NDMF 1.14.8 of hoger. Gebruik je oudere versies, werk ze dan samen bij in ALCOM / VCC.

## [3.1.4] - 2026-11-11

- Hersteld dat avatarspecifiek toegewezen hurk- en buikliganimaties niet werden toegepast en in plaats daarvan de standaardposes van VRChat verschenen. Dit geldt voor zowel automatische import als handmatige toewijzingen.
- Hersteld dat haar, brillen en andere onderdelen met MA Bone Proxy op hun oorspronkelijke plek bleven bij het bewerken of vooraf bekijken van poses. Ze volgen nu de voorbeeldpose met behoud van de instellingen en plaatsing van de oorspronkelijke avatar.
- Fout hersteld bij de posecorrectie op basis van de kijkpuntpositie tijdens het maken van afbeeldingen van poses zoals ‘仰向け寝_お疲れ’. De afbeeldingen gebruiken een animatie met de pose- en vloercorrecties die tijdens het bouwen worden toegepast.

Werk Unisaki Posing System in ALCOM / VCC bij naar 3.1.4. Kawaii Posing 3.1.2 en Cool Posing 1.1.0 kun je ongewijzigd blijven gebruiken. Gebruik je voorberekening, klik dan na de update op ‘Voorberekening bijwerken’, sla de scène op en bouw en upload de avatar opnieuw.

## [3.1.3] - 2026-11-09

- ‘Poseminiaturen bijwerken’ en voorberekening op een gedupliceerde avatar verwijderen niet langer de poseafbeeldingen van de oorspronkelijke avatar.
- Onterechte melding ‘Instellingen gewijzigd’ na alleen het opnieuw maken van afbeeldingen hersteld, wanneer de voorberekening vóór de eerste scèneopslag of in de Prefab-bewerkingsmodus was uitgevoerd.
- Hersteld dat de voorberekening halverwege kon stoppen als posegegevens van een eerdere voorberekening waren achtergebleven.
- De lijst opent lichter wanneer er nog geen poseafbeeldingen zijn. Ook de wachttijd die Unity bij het starten van voorberekening of bouwen blokkeerde totdat pakketgegevens waren opgehaald, is aangepakt.
- Bewerkingsinstellingen van uitgeschakelde posehulpmiddelen binnen de avatar worden nu ook uit PC- en Android-builds verwijderd.
- ‘Hulp bij deze fout vragen’ kan nu latere diagnosenummers en andere gegevens uit de Console in het concept opnemen, ook als de eerste fouten geen herkenbare oorzaak bevatten. Bij fouten in de clipinstellingen voor ‘Omdraaien’ bevat het concept ook de te controleren punten.

Werk Unisaki Posing System in ALCOM / VCC bij naar 3.1.3. Kawaii Posing 3.1.2 en Cool Posing 1.1.0 kun je ongewijzigd blijven gebruiken. Omdat deze producten een eerdere versie van het gedeelde systeem aangeven, kan tijdens het bijwerken een conflictbevestiging verschijnen. Gebruik je voorberekening, klik dan na de update op ‘Voorberekening bijwerken’, sla de scène op en bouw en upload de avatar opnieuw.

## [3.1.2] - 2026-11-09

- Omhoog gericht gezicht na opstaan uit buikligging met hoofdrotatiecorrectie hersteld.
- Hoofdvergrendeling onder Instellingen → Automatisch hoofd vast op rug blijft beschikbaar zonder Voethoogte. In 3.1.0/3.1.1 verdwenen items keren na update/build terug.
- Voorberekening bijwerken werkt met uitgeschakelde avatarroot.
- Oude gedeelde Controller in Assets verhindert geen generatie na update meer; eigen bewerkingen blijven.
- Uitgeschakeld tool-/ouderobject dat gedeelde Animator blokkeert wordt bij naam getoond en via Instellingen controleren geselecteerd.
- Voorberekeningsdetails tonen welke opties sinds opslag gewijzigd zijn.
- Bij scriptfouten (PS050) tot 5 oorspronkelijke Unity-fouten zichtbaar. De hulpaanvraag opent een te controleren/bewerken concept met versies en foutnummer om te verzenden.

Werk gebruikte voorberekening na de update bij, sla de scène op en bouw/upload opnieuw.

## [3.1.1] - 2026-11-08

- Actieve Vloerhoogte en Omdraaien verschijnen in EX-Instellingen zonder Spiegelen.
- Juiste draaiing voor Benen gestrekt, Ontspannen en Eén knie omhoog behouden na oud ordenen/verwijderen/hernoemen of volledige Unpack met herkenbare bron. Eigen poses, bewust uitgeschakeld Omdraaien en vervangen zijbewegingen blijven.
- Korte buikligging bij avatarselectie en korte rugligging na sprong met alleen buikpose verholpen. Sprongwissel uit te zetten onder Functies → Gemaksfuncties → Liggende poses wisselen door springen; standaard aan.
- Herstelbare verdwenen Animator Controller-verwijzing geeft waarschuwing en wordt uit opties herbouwd; gedeelde verwijzingen blijven.
- Compilatiefouten stoppen de build vroeg met uitleg. Automatisch opruimen wacht zolang referenties niet te controleren zijn.
- Officiële Prefab gekozen bij naamgenoten in het project. Alleen andere regeleinden in de Controller verhinderen voorberekening niet meer.
- Write Defaults van extra FX-lagen zoals Vloerhoogte volgen avataropties.

Werk de gebruikte voorberekening na de update bij op de tool in de scène, sla op en bouw/upload opnieuw.

## [3.1.0] - 2026-11-07

- IK voor ondersteunde poses, avatarspecifieke correcties en bescherming tegen achterwaartse kniebuiging.
- Fotomodus met positie/richting, synchronisatie en zichtbaar eigen hoofd naar keuze.
- Vloerhoogte beweegt het hele lichaam 3m omhoog/omlaag, los van Voethoogte.
- Ademhaling, onderdrukking van standaardrustbeweging en correctie bij afwijkende nekrichting.
- Functies/verbruik in Inspector, zoeken, meer clips, ordenen en eenvoudige Scene-voorbeelden.
- Desktopwissel staan/hurken/zitten versneld.
- Voorberekeningsmeldingen, scrolllast en opruimpauzes verbeterd.
- Onterechte melding en regeneratie bij upload met automatische import en ongewijzigde voorberekening hersteld. Import werkt op de gegenereerde avatar zonder originele handmatige opties te veranderen.
- Omdraaien door hoofdhelling en bewegingen per pose toegevoegd.
- Overname van oude voorinstellingen, eigen import en gegenereerde assets verbeterd.

## [3.1.0-beta.2] - Open bèta (2026-11-05)

- Vaste lengte en hoogte-/diepteverschil (Y/Z) tussen Head en Viewpoint als IK-lengtereferentie.
- Waarschuwingen ook links van Hierarchy-namen, inclusief ontbrekende/verouderde voorberekening en import-/voorinstellingsmeldingen.
- Lang vastlopen door laden van Controllers uit andere scènes tijdens automatisch opruimen hersteld.
- Verlies van voorberekeningshistorie na pose-/functiewijziging hersteld. Nu wijziging na berekening gemeld in plaats van nooit uitgevoerd, ook in Hierarchy.
- Vergelijkingsresultaten voor Inspector/Hierarchy gedeeld om scrollen zonder wijzigingen te verlichten; bij build altijd vergelijken.

## [3.1.0-beta.1] - Open bèta (2026-11-04)

- Normale desktopwissel met één evaluatie voor build en voorberekening; VR en uitzonderingen behouden de oude route.
- Alpha.3 en oudere voorberekeningen als te vernieuwen herkend.
- Blik behouden bij Vloerhoogte in Fotomodus en daarna naar laatste hoogte terug.

- Automatische import detecteert alleen bij generatie en wijzigt geen handmatige opties tijdens build/voorberekening.
- Regeneratie volgt automatische activering, Base-wijzigingen en handmatig wissen, met behoud van gedeelde aanpassingen en herstel van standaardbewegingen.
- Eén Controllerbestand per avatar en scène-GUID; verwijzingen van duplicaten/andere scènes/Prefabs gescheiden voor bijwerken.
- Tijdelijke NDMF-assets bij build, zonder extra bewerkingsbestanden.
- Controle bij openen/opslaan; niet-opgeslagen werk, Undo/Redo en externe verwijzingen beschermd. Alleen zeker ongebruikte eigen bestanden naar prullenbak.
- Rotatie, aanpassing en afspeelpositie van import toegepast; rotatie, RootT/RootQ en Humanoid-verwerking gedeeld met gewone poses.
- Geneste BlendTree-aanpassing gekopieerd voor het doel met behoud van bron en loopmenging.
- Alleen-staan-afspeelpositie op originele beeldsnelheid tot statische pose uitgewerkt zonder lopen te stoppen.

## [3.1.0-alpha.2] - Gesloten test (2026-10-26)

### Correcties en wijzigingen

- Fotomodus/Vloerhoogte ook voor normale/eigen bewegingen zonder pose.
- Vloerhoogte tot 3m boven/onder: 50% origineel/begin, 0% 3m lager, 100% 3m hoger.
- Bron-BlendTree gewijzigd bij alleen-staan-override hersteld.
- Handmatige correctie zonder IK-regels en onnodige meldingen onderdrukt.
- Verwarde concepten bij gelijke namen en gemiste bewegingswissels binnen één asset hersteld.
- Foute startselectie via nummer van uitgeschakelde beginpose hersteld.
- Uitleg in plaats van uitzondering bij niet-ondersteunde AnimatorOverrideController.
- Bewust uitgeschakeld Omdraaien behouden in oude voorinstellingen.
- Functiepictogrammen duidelijker in licht thema.

Controle van blik en vervangen standaardbewegingen in de VRChat-client loopt door.

## [3.1.0-alpha.1] - Voor publicatie

### Toegevoegd

- Activering per functie en ExpressionParameters-verbruik.
- Fotomodus voor verplaatsen/draaien.
- Synchronisatie optioneel: 0 bit lokaal, 16 bit gedeeld.
- Eigen hoofd zichtbaar in Fotomodus.
- Vloerhoogte beweegt lichaam/hoofd 3m boven/onder, 50% origineel/begin, 0% 3m lager, 100% 3m hoger.
- Omdraaien door hoofdhelling en animaties per pose.
- Ademhaling Zwak/Gemiddeld/Sterk/Snel/Aangepast.
- Beweging en menu apart: 0 bit beweging, 1 bit gesynchroniseerd schakelen.
- Standaardwiegen van VRChat uitschakelen.
- Vervorming door nekrichting corrigeren.
- Automatische ledemaat-IK voor ondersteunde poses, globaal of per pose.
- IK in aanpassingen vastleggen slaat resultaat als animatie op.
- Avatarcorrecties, knieachterwaartsbescherming en minimale buiging.
- Eenvoudig voorbeeld in Scene.
- Categorietabs, zoeken, meer clips en doelvolgorde.
- Product-/systeemgeschiedenis in Inspector.

### Wijzigingen

- Voorinstellingen sneller bij tool toevoegen en lijst openen.
- Lijst automatisch vernieuwd na toevoegen/bewerken/verwijderen.
- Inspector in 3 tabs: Functies, Poses en Avatarinstellingen.
- Uitleg/icons toegevoegd en details uniform openklapbaar.
- Ademhaling naar functies en voorinstellingen onderaan avataropties.
- Eigen bewegingstoewijzing los van automatische oorspronkelijke import.
- Minder dubbele voetanimaties van het hele lichaam.
- Miniatuurbijwerking met bevestiging.
- Waarschuwingen bij Instellingen controleren.
- Nieuwe 8bit-Prefabs vervangen door normale functiekeuze, bestaande verwijzingen behouden.
- Minimum VRChat Avatars SDK 3.10.4.

### Correcties

- Fotomodus en vloer ook voor bewegingen zonder pose.
- Originele BlendTree behouden bij alleen-staan-override.
- Handmatige aanpassing zonder geldige IK, onnodige IK-meldingen weg.
- Gelijke posenamen en onzichtbare bewegingswissels binnen een asset hersteld.
- Hergebruik van uitgeschakeld startnummer kiest niet onterecht een andere pose.
- Melding bij niet-ondersteunde AnimatorOverrideController tijdens oorspronkelijke import.
- Omdraaien bewust uit behouden in oude voorinstellingen.
- Pictogramachtergrond verbeterd voor licht thema.

- Ontbrekende Omdraaien-/Vloerhoogte-/Fotomodus-iconen bij toevoegen hersteld.
- Verloren Omdraaien met oude voorinstellingen hersteld.
- Naamsinvoer springt niet naar een andere pose bij openen van details.
- Dichte details na ordenen en Undo/Redo hersteld.
- Overlappend origineel en dubbel getelde plaatsing in voorbeeld hersteld.
- Voorbeeldfouten met ontbrekende componenten hersteld.
- IK-positie/-richting door botassen en schalen hersteld.
- Waarschuwingen/voorberekening direct na wijzigingen vernieuwd.
- Geen oude voorberekening na IK-wijzigingen.
- Build-fouten van extra functies in sommige configuraties hersteld.

## [3.0.16] - 2026-09-14
- Minimum NDMF 1.14.0 vanwege de API `VirtualAnimatorController.SetParameter`.

## [3.0.15] - 2026-09-13
- Grote lichaams-/knieverplaatsing bij nekvergrendeling op de rug met Hips-schaalwijziging en FloorAdjuster hersteld.

## [3.0.14] - 2026-09-09
- Verdwenen Gebaren uit vanaf de tweede tool op één avatar hersteld.
- Ongewenste terugkeer van USSPS_Locomotion naar Standing ondanks SleepDown en dergelijke hersteld.
- Hoogte/X/Z met FloorAdjuster gecorrigeerd, inclusief MA-/AAO-volgorde.
- PosingSystem_Locomotion automatisch hersteld na verwijderen van voorberekende AnimatorController in Generated.
- Build-fout zonder staande poses hersteld.
- Voorinstellingen op avatarnaam gesorteerd.

## [3.0.13] - 2026-09-04
- Zelftransitie naar staan die houdingsherstel instabiel maakte bij direct opstaan na beginnen met hurken in VR hersteld.

## [3.0.12] - 2026-09-04
- Foutieve wijzigingsdetectie zonder voorberekening tijdens NDMF-build hersteld.
- `AddAssetToSameFile` bij toevoegen van assets aan tijdelijke AnimatorController tijdens NDMF hersteld.

## [3.0.11] - 2026-08-31
- Ongeldige Scene voor voorberekeningsavatar met NDMF 1.14.7+ hersteld.
- `MissingReferenceException` door vernietigd LocalizationAsset in NDMF-foutvenster hersteld.

## [3.0.10] - 2026-08-29
- Voorinstellingsassets pas laden bij openen van selectie; cache hergebruiken bij gelijke GUID-index.
- Hierarchy-iconen alleen na wijzigingen evalueren en menuzoeken delen in cache; periodiek vastlopen in scènes met veel tools verminderd.
- `ArgumentException` door dubbele parameters bij meerdere tools in één voorberekening hersteld.

## [3.0.9] - 2026-08-26
- NullReferenceException voorkomen als VRCAvatarDescriptor niet uit PosingSystem kan worden verkregen, met verwijzing naar benodigde logs.
- `Avatar is null` door hergebruik van NDMF-tijdelijke voorbeeldavatars in latere builds/voorberekeningen hersteld. Conversie los van voorbeeldcache en botsende tijdelijke namen voorkomen.
- Niet-opgeslagen voorbeeldverwijzing van 「可愛いポーズ」 en groeiend aantal verborgen avatars hersteld. Voorbeelden uitgesloten van scèneopslag en oude opgeruimd bij laden, Play en scriptverversing.

## [3.0.8] - 2026-08-18
- Unity Assertion en risico op ongeldige posedata bij hercorrectie van hoogte met FloorAdjuster e.d. hersteld.
- Hoogtemeting beschermd tegen invloed op originele avatar en AnimationMode van andere tools.

## [3.0.7] - 2026-08-12
- Verschoven blik en abnormale knieën in rugligging met hoogtetools zoals FloorAdjuster hersteld.
- Fout met PosingSystem buiten avatar hersteld (dank aan PancakeTorto1se).
- Doorgaan na mislukte upload en vervolgerrors hersteld.
- Onterechte wijzigingen direct na voorberekening hersteld.
- Automatische bewegingsimport verbeterd.
- Waarschuwingen voor bijzondere rigs toegevoegd.
- Wijzigingsbevestiging en spiegelen van aanpassingswaarden toegevoegd (dank aan kraihd).
- Uitleg bij fouten van andere tools en controles op foutgevoelige punten toegevoegd.

## [3.0.6] - 2026-03-17
- Sterk vervormde houdingen op avatars met eigen postuurbesturing hersteld.

## [3.0.5] - 2026-01-31
- Unity-crash met bepaalde ExpressionMenus hersteld.
- Problemen met ごろ寝EX-integratieprefab hersteld (dank aan あずき).
- Rotatiefout bij combineren van aanpassingsanimaties hersteld.

## [3.0.4] - 2026-01-11
- Avatar in Prefabs deels verbeterd.
- Licentieverwijdering toegevoegd.
- Nekproblemen in veel poses hersteld.
- Inspector iets lichter te openen.
- Pictogrammen ook bij voorberekening en tekst van avatarbijwerking gewijzigd.
- Geen waarschuwing zonder ooit voorberekenen, omdat veel gebruikers dit niet lijken te doen.
- Overbodige bronnen verwijderd.
- Niet-aanpasbare vingers hersteld.

## [3.0.3] - 2026-01-04
- Verkeerde voorinstelling toegepast hersteld (dank aan あずき).

## [3.0.2] - 2026-01-02
- Donker thema ondersteund.
- Posevervorming na draaien in animatieaanpassing hersteld.
- Pictogramformaat/compressie gewijzigd en kleiner formaat optioneel.
- Trackingintegratie en automatische import teruggebracht na verwijdering in 3.0.0.

## [3.0.1] - 2025-12-29
- Standaardbewegingsopties hersteld.
- Spontaan vervormde poses hersteld.

## [3.0.0] - 2025-12-28
- Voorberekening toegevoegd.
- Animatieaanpassing toegevoegd.
- Voorinstellingen toegevoegd.

## [2.2.5] - 2025-05-08
- Compatibiliteit met bepaalde systemen verbeterd.

## [2.2.4] - 2025-04-04
- Niet wisselende poses bij bepaalde avatars en ModularAvatar-versies hersteld.

## [2.2.3] - 2025-03-13
- Foute bewegingen zoals springen van 森羅 hersteld.
- Verkeerde beginwaarde van Gebaren uit hersteld.

## [2.2.2] - 2025-03-06
- Fouten in bepaalde omgevingen hersteld.

## [2.2.1] - 2025-02-05
- Unity-crash hersteld.
- Versie bij naam in NDMF Console toegevoegd.

## [2.2.0] - 2025-02-02
- Gebaren uit voor animatiehanden toegevoegd.

## [2.1.6] - 2025-02-02
- Vervorming met bepaalde tools hersteld.
- Instellingsafhankelijke fouten hersteld.

## [2.1.5] - 2024-12-10
- Conflicten met bepaalde systemen opgelost.
- Verwijderknop Unitypackage toegevoegd.

## [2.1.4] - 2024-12-08
- Avatarafhankelijke fouten hersteld.
- Onbruikbare voetvergrendeling door conflicten hersteld.
- Terugkeer naar VRC-standaard in desktop hersteld.

## [2.1.3] - 2024-12-01
- Posewissel met onjuist VRMode-type in avatars/tools hersteld.
- Parameterconflicten van verschillende typen getoond in NDMF-Console.

## [2.1.2] - 2024-12-01
- Uitleg in NDMF-Console bij fouten van andere tools die het systeem tijdens build laten falen.
- Build-fouten bij bepaalde avatars hersteld.
- Gedrag direct na laden verbeterd.
- Originele locomotie verwijderd wegens onbruikbaarheid op bepaalde avatars.

## [2.1.1] - 2024-11-20
- MergeAnimator-problemen in PosingOverride hersteld.

## [2.1.0] - 2024-11-20
- Inzakkende voeten/heupen op desktop hersteld voor alle poses.
- Wisselen onafhankelijk van hoofdhoogte toegevoegd.
- Geen pictogrammen voor Quest-upload optioneel.
- Avatarwaarschuwingen toegevoegd.
- Conflicten met AFK en armvergrendeling van andere tools opgelost.
- Automatische nekvergrendeling op de rug toegevoegd.

## [2.0.0] - 2024-11-12
- VPM/VCC-versie uitgebracht.
- Weergavenaam bij fouten gewijzigd #1.
- Voorwaarden toegevoegd #5.
