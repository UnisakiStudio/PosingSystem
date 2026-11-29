# Unisaki Posing System

Det fælles positursystem til blandt andet Kawaii Posing og Cool Posing. Med Modular Avatar og NDMF genererer det de nødvendige menuer og animationer ved avatarupload.

Denne README gælder v3.3.0. Den installerede version vises øverst i værktøjets Inspector. Se også [nye funktioner og ændringshistorik](CHANGELOG.md).

## Visningssprog og offlinedokumentation

Vælg visningssprog med ”Language / 言語” øverst i Inspector. Ét valg gælder både Inspector og den genererede VRChat-menu. Upload avataren igen for at ændre sproget i spillet.

Uden et valg bruges computerens sprog, eller engelsk hvis sproget ikke understøttes. Windows, macOS og Linux understøttes. Det seneste valg gemmes i EditorPrefs og bruges i andre projekter for samme OS-bruger på denne computer. Alle positurværktøjer og avatarer bruger samme sprog. En ændring i et hvilket som helst værktøjs Inspector opdaterer den fælles indstilling; sprogvalg for enkelte avatarer ignoreres. Valget synkroniseres ikke til andre computere. Licenslagringen ændres ikke. Sprogknappen vises kun ved den første installationsbekræftelse, hvis der ikke er gemt et sprog. Senere sprogændringer foretages i Inspector.

README, ændringshistorik og vejledning vælges fra den medfølgende [sprogliste](../index.html). Inspector-knapperne til vejledning og ændringshistorik følger også det valgte sprog. Originale brugsbetingelser og referenceoversættelser leveres fortsat separat.

## Positurskift i skrivebordstilstand

Forsinkelsen fra skift mellem stående, hug og siddende til den valgte positur vises er reduceret i skrivebordstilstand. Det gælder almindelige builds og forberegning uden særlige kommandoer eller ekstra opsætning. VR og særlige tilstande bruger den hidtidige behandling. Opdatér ældre forberegninger før upload.

## Installation og opdatering

Følg den købte fils og produktets installationsvejledning, og tilføj positurværktøjet via VCC eller ALCOM. Systemet installeres som en afhængighed af positurværktøjet.

v3.3.0 kræver følgende miljø:

- Unity 2022.3-projekt til VRChat-avatarer
- VRChat Avatars SDK 3.10.4 eller nyere
- Modular Avatar 1.x fra 1.16.2
- NDMF (Non-Destructive Modular Framework) 1.x fra 1.14.8

Bruger du Kawaii Posing, skal du opdatere det til 3.2.0 i ALCOM / VCC og kontrollere, at Unisaki Posing System også er 3.3.0. Bruger du forberegning, skal du trykke ”Opdatér forberegning”, gemme scenen og uploade avataren.

Cool Posing 1.3.0 bruger det fælles system 3.3.0. Opdatér produkt og fælles system sammen til kompatible versioner.

### Til brugere af 8bit-versionen

Nye tilføjelser bruger det almindelige Prefab. Slå unødvendige muligheder fra under ”Funktioner” for at reducere forbruget. Kun positurvalg bruger som udgangspunkt 8 bit.

Ældre 8bit-Prefab bevares i hvert produkts ”Editor/Legacy” for eksisterende avatar- og forudindstillingsreferencer. Du behøver ikke slette eller erstatte Prefab for at fortsætte med dem. Valg af 8bit-version i Unitys menu for nye tilføjelser er afskaffet.

## Sådan læses indstillingerne

Vælg ”可愛いポーズ”, ”カッコいいポーズ” eller det tilsvarende objekt inde i avataren i Hierarchy for at konfigurere værktøjet.

| Fane | Indstillinger |
| --- | --- |
| Funktioner | Spilmenuer, praktiske funktioner, ikoner og ExpressionParameters-forbrug |
| Positurer | Valg, tilføjelse og rækkefølge, Scene-forhåndsvisning, detaljer og animationsjustering |
| Avataropsætning | Tilpasning til kropsbygning, knækorrektion, import af oprindelige/egne bevægelser og forudindstillinger |
| Menu | Rediger den cirkulære menu, og opret mapper |

”Åbn indstillinger” åbner detaljer under det aktuelle punkt. Vejrtrækning konfigureres også under ”Funktioner”.

Via hjælp/ændringshistorik øverst åbner du vejledning, support og ændringshistorik. Du kan skifte mellem produktets og Unisaki Posing Systems historik.

Træk punkter fra listen til hjulet for at placere den samme kontrol flere steder. En deaktiveret funktion aktiveres, når du tilføjer den. Skriv et mappenavn, tryk på +, og træk punkter ind i mappen. Åbn positurvælgeren for at se aktive positurer efter type. Hvis en positur ligger uden for sin oprindelige type, skal du åbne dens punkt i spilmenuen og vælge posituren der.

Samme element kan placeres i flere menuer. Trækker du den sidste kopi til papirkurven, slås den tilknyttede funktion fra. Slå den til igen på fanen med funktioner for at gendanne elementet.

## Funktioner og ExpressionParameters-forbrug

Valg under ”Funktioner > Menufunktioner” vises i spilmenuen. ”Spejlvend” giver for eksempel mulighed for at skifte spejling i spillet; valget i Inspector tvinger ikke alle positurer til altid at være spejlede.

| Funktion | Ekstra bitforbrug |
| --- | ---: |
| Spejlvend | 1 bit |
| Gestus fra | 1 bit |
| Animér vejrtrækning | 0 bit |
| Vejrtrækning (til/fra i spillet) | 1 bit |
| Fodhøjde | 0 bit |
| Gulvhøjde | 0 bit |
| Fototilstand (kun lokalt) | 0 bit |
| Synkronisér Fototilstand | 16 bit |
| Hold hovedet synligt i Fototilstand | 0 bit |
| Slå VRChats svajen i stilstand fra | 0 bit |
| Reducér forvrængning fra hovedrotation | 1 bit |
| Vend dig | 1 bit |

Hver klient beregner hovedets hældning. Kun den faktiske aktivering af vendingen synkroniseres. Når nakken låses op, gendannes den oprindelige indstilling.

Totalen omfatter positurværktøjerne på avataren, ikke hele avataren med tøj og andre værktøjer. Fælles indstillinger tælles ikke dobbelt ved flere positurværktøjer. Hvis antallet af positurer overstiger det normale nummerområde, kræver positurvalg også ekstra bit.

### Fodhøjde og gulvhøjde

- ”Fodhøjde”: justerer fodsidens højde med hovedet på samme sted. Bruges til at tilpasse fødder til gulv eller seng.
- ”Gulvhøjde”: flytter hele kroppen inklusive hovedet op/ned. 50% er oprindelig højde, 0% er 3m ned og 100% er 3m op. Standardværdien er 50%.

Begge findes under ”Indstillinger” i spillet, med Gulvhøjde efter Fodhøjde. Gulvhøjde flytter op/ned fra midten, og tæt på 50% vender kroppen tilbage, så korrektionen afsluttes. Der er ingen separat svæveknap. Synspunktet korrigeres, når svævningen starter, og mens gulvhøjden betjenes.

For almindelige animationer genererer Fodhøjde ikke længere dublerede helkropsbevægelser til højdejusteringen. Det reducerer animationsdata, men betyder ikke, at hele avatarens størrelse altid bliver en tredjedel.

### Fototilstand

1. Aktivér ”Funktioner > Menufunktioner > Fototilstand”.
2. Åbn Fototilstand i VRChat og vælg en positur med ”Vælg positur”.
3. Flyt op til 3m frem med ”Afstand” og drej med ”Retning”. Ved afstand over 0 vender avataren mod dig.
4. Aktivér ”Lås fødder” efter behov. Fødderne låses ikke automatisk ved start, så du kan placere avataren først. Hvis Gestus fra er tilføjet, kan du også skifte håndform her.
5. ”Afslut foto” nulstiller afstand/retning og låser fødderne op.

Bevægelse og rotation i Fototilstand bruger 0 bit, når de kun vises lokalt. Aktivér ”Praktiske funktioner > Synkronisér Fototilstand”, hvis andre skal se position og retning. Det bruger i alt 16 bit.

Aktivér ”Praktiske funktioner > Hold hovedet synligt i Fototilstand”, hvis dit eget avatarhoved forsvinder tæt på kameraet. Det påvirker kun din visning under fotografering og vender tilbage til normal visning bagefter.

### Skift liggende positurer ved at hoppe

Med både ryg- og mavepositur valgt kan du hoppe på stedet for at skifte. Med kun én valgt bevares den. Slå ”Skift liggende positurer ved at hoppe” fra under Unitys ”Funktioner → Praktiske funktioner”, hvis du ikke ønsker hoppeskift. Det bruger 0 ekstra synkroniserede bit. Med flere positurværktøjer på en avatar gælder deaktivering i ét værktøj for hele avataren.

### Vend dig

I understøttede liggende positurer vender kroppen jævnt, når hovedet hældes mod venstre eller højre. Funktionen understøtter ikke automatisk alle liggende positurer.

1. Aktivér ”Funktioner > Menufunktioner > Vend dig”.
2. Åbn ”Detaljer” for den ønskede liggende positur under ”Positurer” og slå ”Aktivér Vend dig” til.
3. Angiv en sidelæns animation under ”Sidepositur til vending”. Vendinger til begge sider dannes ud fra originalposituren og sideposituren. Justér ”Styrke af gulvkorrektion” efter behov.
4. Vælg den understøttede positur i VRChat og slå Vend dig til. Nakkelåsen skal være slået fra.

I positurer med Vend dig bestemmer hovedhældningen animationens afspilningsposition, så almindelig MotionTime ikke kan bruges. Vil du bruge en færdig vendeanimation, skal du angive den i det almindelige animationsfelt og lade ”Sidepositur til vending” stå tomt. Animationens position 0 skal være venstre side, 0.5 rygliggende og 1 højre side.

### Vejrtrækning og standardsvajen

”Funktioner > Praktiske funktioner > Animér vejrtrækning” får blandt andet brystkassen til at bevæge sig med vejrtrækningen. Under ”Åbn indstillinger” kan hver kategori bruge Ingen, Svag, Middel, Stærk, Hurtig eller Egen. Hurtig giver hurtigere vejrtrækning; Egen lader dig angive din egen vejrtrækningsanimation.

Selve vejrtrækningsbevægelsen bruger 0 bit. Aktivér også ”Menufunktioner > Vejrtrækning” for at stoppe og genstarte den i VRChat. Til/fra-synkronisering bruger 1 bit. Styrken øger ikke bitforbruget.

Nakke, skuldre og arme følger brystkassen for at begrænse hovedets og hændernes bevægelse. Positionerne er ikke helt låste, så vælg styrke efter kropsbygning og positur.

”Praktiske funktioner > Slå VRChats svajen i stilstand fra” dæmper den bevægelse, VRChat normalt tilføjer i stilstand. Det er som standard slået fra og bevarer værktøjets egen vejrtrækning og andre tilpassede bevægelser. Det kan vælges uden vejrtrækning og bruger ingen ekstra bit. Det stopper ikke svajen, der skyldes andet end standardanimationen i stilstand.

Ved flere positurværktøjer gælder standsning af standardsvajen i ét af dem for hele avataren. Slå indstillingen fra i alle værktøjer og upload igen for at gendanne den.

### Reducér forvrængning fra hovedrotation

Brug dette, hvis posituren forvrænges, når nakkelåsen frigives, fordi hovedets retning afviger fra originalposituren. Det findes under ”Funktioner > Praktiske funktioner” og tilføjer ingen særlig spilmenu. Med låst nakke bruges originalpositurens retning. Rygliggende positurer undtages fra korrektionen for at bevare den oprindelige opadretning.

### Menuikoner

- ”Generér positurikoner”: opretter billeder af avataren i hver positur til menuen. Positurer bliver lettere at kende, men billedgenerering øger byggetiden.
- ”Reducér ikonstørrelse”: sænker opløsningen for at mindske avatarens størrelse.

Der genereres ikke positurikoner til Android. Brug ”Tag ikoner igen” efter ændringer af for eksempel tøj. Positurlistens billeder opdateres med ”Opdatér positurminiaturer”. Læs bekræftelsesdialogen før disse tidskrævende handlinger.

## Tilføjelse, rækkefølge og forhåndsvisning

Vælg kategori til venstre under ”Positurer”. Den øverste fane med forstørrelsesglasset søger efter navne på tværs af kategorier. Under ”Detaljer” samles animation, ikon, MotionTime og andre indstillinger.

Tilføj flere animationer ved at trække dem til tilføjelsesfeltet, eller vælg dem i Project og tryk ”Importér klip valgt i Project”. Dubletter af samme klip fjernes.

Vælg en målplacering under ”Detaljer > Rækkefølge” for at omarrangere. Op-/nedknapperne kan også bruges. Detaljernes åbne/lukkede tilstand bevares ved flytning.

”Forhåndsvisning” viser posituren i Scene uden at åbne justeringsvinduet. Den oprindelige visning vender tilbage bagefter. Denne lette forhåndsvisning kører ikke MA eller NDMF, så tøj og eksempelvis FloorAdjuster, der indarbejdes ved build, kan give et andet slutresultat. Kontrollér også endeligt tøj og gulvkontakt efter avatarbuild.

## Animationsjustering og automatisk justering af lemmer (IK)

Åbn ”Animationsjustering” under ”Positurer” for at finjustere krop og lemmer med forhåndsvisning. Gem derefter justeringsanimationen med vinduets gemmefunktion.

I understøttede produkter og positurer tilpasses lemmernes position til avatarens kropsbygning. ”Aktivér automatisk justering af lemmer” i animationsjusteringen styrer helheden, og ”Aktivér IK til denne positur” styrer hver positur. Positurer uden automatisk justering viser dette.

Tryk ”Indarbejd IK i justeringer” for at arbejde manuelt videre fra automatisk justering. Det aktuelle IK-resultat skrives til en ny justeringsanimation, og IK slås fra for denne avatars positur. Originalanimationen bevares. Knappen kræver automatisk justering både globalt og for posituren samt gyldige IK-indstillinger.

”Forhindr bagudbøjning af knæ” under ”Avataropsætning” styrer knækorrektion. Vinklen angives under ”Mindste knæbøjning (grader)” i detaljerne. ”Aktivér avatarspecifik korrektion” kræver tilsvarende korrektionsdata. Korrektioner, der overlapper automatisk lemjustering, kan være uforenelige.

## Oprindelige positurer, egne bevægelser og forudindstillinger

Disse konfigureres under ”Avataropsætning”.

- ”Brug oprindelige stående, hug- og mavepositurer”: importerer automatisk avatarens oprindelige positurer.
- ”Brug egne bevægelser”: åbn importindstillinger og angiv bevægelser særskilt for stående, hug (Crouching), maveliggende (Prone) osv. Normalt bruges én bevægelse pr. type.
- ”Integrér sporingslåsninger med andre værktøjer”: aktivér, hvis låsningerne ikke fungerer med andre værktøjer.

Manuel angivelse af bevægelser i importindstillingerne er adskilt fra automatisk import af oprindelige positurer.

Forudindstillinger findes nederst på fanen. Søg efter navn og skift positurindstillinger med ”Anvend denne forudindstilling”. De bruges primært til startopsætning og erstatter aktuelle indstillinger. Gem derfor egne justeringer før skift.

Visning af listen læser kun navne og oplysninger om understøttede avatarer. Justeringsanimationer læses først, når den valgte forudindstilling anvendes. Heller ikke første listeoprettelse forudindlæser alle avatarers animationer.

Listen er opdelt i ”Passer til avataren”, ”Brugerforudindstillinger” og ”Officielle Unisaki Studio-forudindstillinger”. ”Skjul medfølgende forudindstillinger” deles i projektet. Listen opdateres ved tilføjelse, ændring og sletning. Tryk ”Genindlæs”, hvis visningen ikke ændres.

## Forberegning og advarsler

Når ”Brug oprindelige stående, hug- og mavepositurer” er aktiv, registreres bevægelser fra avatarens Base ved hver generering. Resultatet skrives ikke til manuel import, så listen forbliver uden tildelinger, hvis kun automatisk import bruges. Ændringer af Base og automatisk imports til/fra gælder næste generering.

Automatisk import ved upload gælder buildkopien. Scenens originalobjekt, importindstillinger og oprindelige Controllers og bevægelser ændres ikke. Hvis en forberegning findes og input er uændret, genbruges resultatet.

Manuelle tildelinger har prioritet for deres type, inklusive rotation, justeringsanimation og afspilningsposition. Hvis ”Brug” slås fra eller den angivne bevægelse fjernes, stoppes automatisk import for typen. ”Ryd manuelt valg” fjerner typens indstillinger og justeringer, så aktiv automatisk import registrerer igen næste gang. Handlingen kan fortrydes med Undo. Ved flere ældre indstillinger for samme type prioriteres den gyldige indstilling valgt i Inspector.

Ældre automatisk tilføjede indstillinger slettes ikke automatisk, da de ikke kan skelnes fra manuelle og justerede. Brug ”Ryd manuelt valg” kun til de typer, der skal tilbage til automatisk import. Har samme avatar flere produkter, gælder de andre produkters manuelle valg også for de fælles oprindelige positurer.

Forberegning genbruger genererede data for at forkorte avatarbyggetid. Opret eller opdatér med ”Opdatér forberegning”. Et almindeligt avatarbuild genererer også nødvendige data, så manuel forberegning er ikke nødvendig hver gang.

Ændringer medfører opdateringsbehov, vist under ”Kontrollér indstillinger” øverst i Inspector og med Hierarchy-markeringer. Opdatér forberegning efter ændrede positurer eller IK for at reducere senere byggetider.

”Indstillinger for advarselsvisning” findes i ”Kontrollér indstillinger”. Du kan skjule advarselstyper eller Hierarchy-markeringer. Det løser ikke problemer eller opdaterer genererede data; fejl og nødvendig generering består.

## Bemærkninger om brug

- Beregnet til 3-punktssporing og skrivebordstilstand. Positurlåsning med fuldkropssporing understøttes ikke.
- Kropsbygning og ændringer kan kræve ekstra justering af gulvkontakt og tøj.
- Særlige Base-lag eller andre positurværktøjer kan give uventede resultater.
- Bevægelse/rotation i Fototilstand og Gulvhøjde korrigerer værktøjspositurer samt standard-/egne bevægelser uden valgt værktøjspositur. Kontrollér synspunkt og standardbevægelser erstattet i VRChat i den faktiske klient.

## Brugsbetingelser og support

Kildekode og ressourcer er ikke open source. Brug kræver et gyldigt produktkøb og accept af [medfølgende brugsbetingelser](../../../%E3%82%86%E3%81%AB%E3%81%95%E3%81%8D%E3%83%9D%E3%83%BC%E3%82%BA%E3%82%B7%E3%82%B9%E3%83%86%E3%83%A0%E5%88%A9%E7%94%A8%E8%A6%8F%E7%B4%84%EF%BC%88%E6%97%A5%E6%9C%AC%E8%AA%9E%E7%89%88%EF%BC%89.pdf).

- [Kawaii Posing-vejledning](https://docs.unisakistudio.jp/kawaiiposing/manual/)
- [Cool Posing-vejledning](https://docs.unisakistudio.jp/coolposing/manual/)
- [Kontakt](https://help.unisakistudio.jp/)

Ved fejlrapportering skal du oplyse produktets og Unisaki Posing Systems version, versioner af Unity, VRChat SDK, Modular Avatar og NDMF, avatar, trin til at genskabe fejlen og fejlteksten fra Console.
