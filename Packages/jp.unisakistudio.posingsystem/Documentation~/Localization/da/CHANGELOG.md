# Ændringshistorik

## [3.3.8] - 2026-12-31

- I VR rejser avataren sig ikke længere kortvarigt ved skift af stilling, hvis en tidligere valgt positur ikke længere findes i menuen, f.eks. efter at den er blevet deaktiveret.
- Hvis det ikke er muligt at finde ud af, hvor de genererede filer skal gemmes, forsøger forberegningen ikke længere at gemme eller flytte dem med en tom sti.

## [3.3.7] - 2026-12-27

- I skrivebordstilstand rejser avataren sig ikke længere kortvarigt ved hurtige skift fra hugstilling til liggende stilling.
- Rettede en fejl, der ved visse højdegrænser fik avataren til at blive siddende på hug i stedet for at lægge sig.
- En fejl ved oprettelse af vinduer i Unity registreres nu, så der ikke gøres endnu et forsøg på at åbne en dialogboks.
- Med Avatar Optimizer optages uændrede miniaturebilleder af positurer ikke længere på ny hver gang.
- Rettede en fejl, hvor avataren kunne miste ikke-gemte meshes, materialer eller teksturer ved gentagen opdatering af posernes miniaturebilleder.
- Hvis du bruger VRCFury fra version 1.1559.0 til og med 1.1561.0 sammen med Avatar Optimizer, vises der nu en besked før forberegning eller opdatering af positurminiaturer. Beskeden advarer om, at behandlingen kan tage længere tid, og forklarer, hvordan du opdaterer VRCFury.

## [3.3.6] - 2026-12-23

- Den automatiske låsning af hovedet ophæves nu, når du rejser dig fra rygliggende stilling, slår automatisk låsning fra, eller når betingelserne for oplåsning ved rulning er opfyldt. Manuel låsning bevares.
- Den gemte indstilling for ”Gestus fra” overskrives ikke længere ved opstart.
- Avataren bliver ikke længere liggende, hvis du rejser dig fra en dyb siddestilling eller en liggende stilling og samtidig ændrer valget af den oprindelige positur.
- Avataren rejser sig ikke længere kortvarigt, når du fravælger en siddende eller liggende positur.
- I skrivebordstilstand ser du og andre nu samme kropsstilling, når du er tæt på højdegrænsen.
- Hvis du vælger en positur på maven og slår ”Ignorér hovedhøjde” til, indtager avataren ikke længere den liggende standardpositur først.
- Hvis du ligger på ryggen og hopper, mens du bevæger dig sidelæns i en bestemt retning, vender avataren sig ikke længere utilsigtet om på maven.
- Når kropsstillingen er låst med ”Ignorér hovedhøjde”, kan du nu bruge genvejen til at fravælge en positur og vælge den igen, selv efter at du har lukket mappen.
- Hvis du har kontakt med jorden, og den modsatte positur allerede er valgt, når du fravælger den aktuelle positur, skifter du direkte mellem at ligge på ryggen og på maven uden at gå via den liggende standardpositur.
- Rettede en fejl, der kunne få forudindstillinger oprettet med et værktøj i en avatars prefab til at mangle i en anden prefab eller blive vist for det forkerte værktøj.
- Rettede en fejl i Inspector, som kunne opstå, når det valgte værktøj blev slettet eller ikke længere var tilgængeligt.

## [3.3.5] - 2026-12-18

- Hvis MA Parameters mangler i en anden positurkonfiguration på samme avatar, kan du nu inden forberegningen se, hvilken konfiguration det drejer sig om.
- Hvis alle animationsfelter for standardpositurerne er tomme, får du nu inden genereringen vist, hvordan du gendanner referencerne til animationerne under ”Kontrollér indstillinger”.
- Vi har tilføjet vejledning og diagnosticeringsoplysninger til de tilfælde, hvor Unity ikke kan åbne et vindue under opdateringen af positurminiaturerne.

## [3.3.4] - 2026-12-17

- Når du flytter eller kopierer en positur ud af den oprindelige gruppe, kan du nu vælge den uden at åbne en ekstra undermenu. Åbn som før menuen for den gruppe, du vil låse med »Ignorér hovedhøjde«.
- Vi har afviklet integrationerne med andre produkter og fjernet ”Produktintegrationer” fra Unity-menuen.
- Hvis en standardpositur mangler sin animation, kan du nu gendanne referencen under ”Kontrollér indstillinger”.

## [3.3.3] - 2026-12-14

- Unity går i kortere tid i stå ved lagring og ændring af indstillinger i scener med mange gamle genererede filer. Ved gentagen forberegning springes trin med uændrede input over.
- Rettet en fejl, hvor billeder af positurer forsvandt efter kopiering af en avatar eller en mislykket optagelse. Deaktiverede positurer overskriver ikke længere andre billeder. Hvis lagring mislykkes, gendannes data ved næste build.
- Modstridende erstatninger i Modular Avatar og det inkompatible Kawaii Sitting registreres på forhånd. Der vises en advarsel ved uoverensstemmelser i parametertyper og en knap til at rette understøttede indstillinger. PS036 viser fejlkoder og årsager fra NDMF, når de er tilgængelige.

## [3.3.2] - 2026-12-04

- Rettede automatisk låsning af hovedet ved vending og menuplacering af omdøbte stillinger eller stillinger med samme navn. Forbedrede advarsler ved import af bevægelser og oprydning efter installation.

## [3.3.1] - 2026-12-01

- I indstillingstjekket kan du slå Auto-Footsteps fra eller starte en forberegning. Før bygning vises manglende avatar- og menureferencer, problemer med rulning og kompileringsfejl. Eksterne værktøjer navngives, når fejlkilden er kendt.

## [3.3.0] - 2026-11-30

- Rediger den cirkulære menu, og opret mapper

- Samme element kan placeres i flere menuer. Trækker du den sidste kopi til papirkurven, slås den tilknyttede funktion fra. Slå den til igen på fanen med funktioner for at gendanne elementet.

## [3.2.1] - 2026-11-25

- Den automatiske retningsjustering af sideposen ved generering af vendinger er fjernet. Orienteringen fra kildeanimationen bevares. Opdater eksisterende forberegninger.

- Fodhøjde 8 → 0 bit, Gulvhøjde 8 → 0 bit, Vend dig 10 → 1 bit. Hver klient beregner hovedets hældning. Kun den faktiske aktivering af vendingen synkroniseres. Når nakken låses op, gendannes den oprindelige indstilling.

- Rettede et problem, hvor tænd/sluk-punkterne i avatarens egen menu holdt op med at virke, og ansigtsudtryk ændret med håndbevægelser ikke vendte tilbage til normal, når ”Hold hovedet synligt i Fototilstand” var slået til. Det skete på avatarer med Write Defaults slået til.
- Rettede et problem, hvor blot det at tilføje poseværktøjet kunne få tænd/sluk-punkterne i avatarens egen menu til at holde op med at virke eller forhindre ansigtsudtryk i at vende tilbage til normal. Det skete på avatarer, hvor Write Defaults slået til og fra er blandet.

## [3.2.0] - 2026-11-22

### Tilføjet

- Inspector, redigeringshandlinger, installationsdialoger, standardpositurnavne og genererede VRChat-menuer kan vises på 30 sprog.
- Inspector og spilmenu bruger fælles sprogvalg. Først bruges computerens sprog, og seneste valg genbruges i andre projekter for samme OS-bruger.
- README, ændringshistorik og offlinevejledning kan åbnes på valgt sprog.
- Visningsnavne for 128 standardpositurer og funktionsbeskrivelser følger eksisterende terminologi.

### Ændret

- Når positurer ikke kan genereres på grund af en kompileringsfejl (PS050), angiver meddelelsen nu, hvilket værktøj fejlen opstår i. Fejlene vises også lige efter en genstart af Unity, og når visningen i Console er filtreret.
- Opdateringen af forberegningen tager kortere tid. Jo flere positurer der bruger “Vend dig”, desto større er effekten.
- Når en funktionsbeskrivelse på japansk eller kinesisk ombrydes, begynder en linje ikke længere med punktum eller komma.
- Når positurminiaturerne ikke kan opdateres på grund af en fejl i et andet værktøj (PS036), angiver meddelelsen nu, hvilket værktøj fejlen opstår i, og viser fejlen.
- Rettede et problem, hvor en forberegning, der allerede var opdateret, kunne bede om opdatering igen, hver gang Unity blev genstartet. Det skete, når "Brug oprindelige stående, hug- og mavepositurer" var slået til for en avatar med sin egen Controller i Base-laget.
- Rettet, at tøj og hår monteret med MA Merge Armature blev på deres oprindelige plads under redigering eller forhåndsvisning af positurer. De følger nu forhåndsvisningens positur, mens originalavatarens indstillinger og placering bevares.
- Rettet, at hovedets position blev forskudt i rygliggende og lignende positurer på avatarer med ændret samlet skala eller med MA Floor Adjuster, så benene kunne blive helt strakte i VRChat. Det samme skete med positurer ændret i animationsjustering og med nogle egne positurer.
- Rettede et problem, hvor scripts i Unisaki Posing System gav en kompileringsfejl (CS1061) i projekter med en Modular Avatar-version før 1.17.0, så positurværktøjerne ikke kunne bruges.
- Rettede et problem, hvor forberegningen eller avatar-buildet stoppede med “RootT-forskydningen til hovedcentrering ved vending kunne ikke måles”, når hovedets position ikke kunne måles i en positur, der bruger Vend dig. Sådanne positurer fortsætter nu uden korrektion af hovedets position, og der vises en advarsel i Console.
- Rettede et problem, hvor avataren blev i den liggende positur, selv om du stod, hvis du vendte dig med et hop, mens du lå, og rejste dig straks efter, før du landede. Den vendte først tilbage, når du lagde dig igen. Bruger du forberegning, skal du trykke ”Opdatér forberegning”.
- Rettede et problem, hvor benene ikke længere havde positurens form, hvis du satte dig på en stol eller lignende i en verden i blot få sekunder og rejste dig igen. Det vendte først tilbage, når du skiftede positur. Rettede også, at synspunktet på skrivebordet ikke længere passede til posituren, når du havde rejst dig fra en stol.
- Rettede et problem, hvor et tryk på ”Nulstil avataren til T-positur” også satte kropsbygningen, der var tilpasset med knoglernes skala eller position, og endda selve avatarens position, rotation og skala tilbage til den oprindelige models værdier. Kropsbygning og placering forbliver nu uændret; kun posituren nulstilles.

### Kompatibilitet

- Eksisterende avatarindstillinger, egne navne, assetreferencer, parameteridentifikatorer og licenslagring bevares.
- De angivne versionskrav svarer nu til de versioner, der er bekræftet at virke. Modular Avatar 1.16.2 eller nyere og NDMF 1.14.8 eller nyere kræves. Bruger du ældre versioner, så opdatér dem sammen i ALCOM / VCC.

## [3.1.4] - 2026-11-11

- Rettet, at avatarspecifikke animationer tildelt hug og maveliggende ikke blev anvendt, så VRChats standardpositurer blev brugt i stedet. Det gælder både automatisk import og manuelle tildelinger.
- Rettet, at hår, briller og andre dele monteret med MA Bone Proxy blev på deres oprindelige plads under redigering eller forhåndsvisning af positurer. De følger nu forhåndsvisningens positur, mens originalavatarens indstillinger og placering bevares.
- Rettet fejl i positurkorrektion baseret på synspunktets position ved optagelse af billeder af positurer som ”仰向け寝_お疲れ”. Billederne bruger en animation med de positur- og gulvkorrektioner, der anvendes ved build.

Opdatér Unisaki Posing System til 3.1.4 i ALCOM / VCC. Kawaii Posing 3.1.2 og Cool Posing 1.1.0 kan fortsat bruges uden ændringer. Brugte du forberegning, skal du trykke ”Opdatér forberegning” efter opdateringen, gemme scenen og bygge og uploade avataren igen.

## [3.1.3] - 2026-11-09

- ”Opdatér positurminiaturer” og forberegning på en duplikeret avatar sletter ikke længere originalavatarens positurbilleder.
- Rettet visningen af ”Indstillinger ændret” efter blot at tage billederne igen, når forberegningen var udført før scenens første lagring eller i Prefab-redigeringstilstand.
- Rettet, at forberegning kunne stoppe undervejs, hvis der var positurdata tilbage fra en tidligere forberegning.
- Lettere åbning af listen, når positurbilleder endnu mangler. Ventetiden, der låste Unity, indtil pakkeoplysninger var hentet ved start af forberegning eller build, er også revideret.
- Redigeringsindstillinger for positurværktøjer, der er deaktiveret i avataren, fjernes nu også ved PC- og Android-builds.
- ”Spørg om denne fejl” kan nu medtage senere diagnosenumre og andre oplysninger fra Console i kladden, selv om de første fejl ikke viser en forståelig årsag. Ved fejl i klipindstillingerne for ”Vend dig” indeholder kladden også punkter, der skal kontrolleres.

Opdatér Unisaki Posing System til 3.1.3 i ALCOM / VCC. Kawaii Posing 3.1.2 og Cool Posing 1.1.0 kan fortsat bruges uden ændringer. Da produkterne angiver en tidligere version af fællessystemet, kan der vises en konfliktbekræftelse under opdateringen. Brugte du forberegning, skal du trykke ”Opdatér forberegning” efter opdateringen, gemme scenen og bygge og uploade avataren igen.

## [3.1.2] - 2026-11-09

- Rettet, at ansigtet blev ved at vende opad efter oprejsning fra maveliggende med ”Reducér forvrængning fra hovedrotation”.
- Hovedlås kan skiftes via EX-menuens ”Indstillinger → Automatisk hovedlås på ryggen” selv med Fodhøjde fra. Punkter, som forsvandt i 3.1.0/3.1.1, vender tilbage ved build efter opdatering.
- ”Opdatér forberegning” virker nu også med selve avataren deaktiveret i Unity.
- Rettet manglende positurgenerering efter opdatering, hvis en ældre fælles positur-Controller lå i Assets. Egne Controller-indstillinger bevares.
- Ved deaktiveret værktøj eller forælder, som hindrer fælles positur-Animator, vises målets navn. Åbn stedet via ”Kontrollér indstillinger → Vælg mål”.
- Ændrede forberegningsindstillinger kan sammenlignes med sidste lagring via ”Detaljer → Se ændringer siden lagring”.
- Ved scriptfejl, som stopper build (PS050), vises op til 5 oprindelige Unity-fejl. Via forespørgsel om fejlen kan du gennemse, redigere og sende et udkast med Unity-/værktøjsversioner og fejlnummer.

Brugte du forberegning, skal du trykke ”Opdatér forberegning” efter opdateringen, gemme scenen og bygge og uploade avataren igen.

## [3.1.1] - 2026-11-08

- Aktive Gulvhøjde og Vend dig vises under Indstillinger i VRChats EX-menu, selv om Spejlvend er fra.
- Korrekte vendinger bevares for Ben strakt ud, Afslappet og Ét knæ op efter omarrangering, sletning eller omdøbning i ældre versioner, også efter fuld Unpack hvis oprindelsen kan identificeres. Egne positurer, bevidst deaktiverede vendinger og erstattede sidebevægelser bevares.
- Rettet kort maveliggende ved avatarvalg i VRChat og kort rygliggende ved hop med kun mavepositurer valgt. Hoppeskift slås fra under ”Funktioner → Praktiske funktioner → Skift liggende positurer ved at hoppe” og er aktivt som standard.
- Mistet reference til fælles positur-Animator Controller giver advarsel og genskabes fra indstillinger, når muligt. Referencer delt mellem avatarer bevares.
- Ved kompileringsfejl stoppes build i begyndelsen med forklaring. Automatisk oprydning af genererede Controllers udsættes, mens scriptfejl forhindrer referencekontrol.
- Officielt Prefab prioriteres ved tilføjelse, selv om et andet produktnavngivet Prefab findes. Forberegning fortsætter også ved forskelle kun i fælles Controllers linjeskift.
- Write Defaults for værktøjets FX-lag, såsom Gulvhøjde, følger avatarens indstillinger.

Brugte du forberegning, skal du efter opdateringen trykke ”Opdatér forberegning” på scenens værktøj, gemme scenen og bygge og uploade avataren igen.

## [3.1.0] - 2026-11-07

- Tilføjet automatisk lemjustering (IK) til kropsbygningen for understøttede positurer, avatarspecifik korrektion og beskyttelse mod bagudbøjede knæ.
- Position og retning kan justeres i Fototilstand med valg af synkronisering og visning af eget hoved.
- Gulvhøjde flytter hele kroppen op til 3m op/ned, separat fra Fodhøjde.
- Tilføjet vejrtrækning, stop af standardsvajen og reduceret forvrængning fra hovedrotation.
- Inspector viser funktioner og parameterforbrug. Søgning, massetilføjelse, omarrangering og let Scene-forhåndsvisning understøttes.
- Hurtigere skift mellem stående, hug og siddende på skrivebordet.
- Forbedrede forberegningsadvarsler efter ændringer, Inspector-rulning og lange stop under genereret oprydning.
- Rettet unødige opdateringsadvarsler og ny generering ved upload med automatisk import og uændret forberegning. Resultater gælder den genererede avatar uden ændring af originalens importindstillinger.
- Tilføjet Vend dig via hovedhældning og bevægelsesvalg pr. positur.
- Forbedret overførsel af ældre forudindstillingers vendinger, import af egne bevægelser og håndtering af genererede assets.

## [3.1.0-beta.2] - Åben beta (2026-11-05)

- IK-længdereference har nu fast længde samt højdeforskel (Y) og dybdeforskel (Z) mellem Head og Viewpoint.
- Inspector-advarsler vises også til venstre for objektnavne i Hierarchy: manglende forberegning, ændringer og aktuelle advarsler fra import og forudindstillinger.
- Rettet lange Unity-stop ved automatisk oprydning, eksempelvis ved sceneåbning, når Controllers fra andre scener blev indlæst.
- Positur-/funktionsændringer sletter ikke længere forberegningshistorik. Ændringer efter forberegning vises i stedet for aldrig udført, også som Hierarchy-advarsel.
- Sammenligningsresultater deles mellem Inspector og Hierarchy for lavere rullebelastning ved uændrede indstillinger og refererede assets. Builds sammenligner stadig hver gang.

## [3.1.0-beta.1] - Åben beta (2026-11-04)

- Normalt positurskift på skrivebordet bruger nu én evaluering i almindelige builds og forberegninger. VR og særlige forhold bevarer den hidtidige vej.
- Forberegninger fra alpha.3 og før kræver nu opdatering.
- Synspunkt bevares ved gulvhøjdeændring i Fototilstand, og nyeste gulvhøjde gendannes efter afslutning.

- Automatisk import registrerer kun ved generering og ændrer ikke manuelle importindstillinger ved forberegning/build.
- Automatisk imports til/fra, ændret Base og ryddede manuelle valg medtages i ny generering. Delte manuelle valg og justeringer bevares på tværs af produkter, og gamle importerede bevægelser vender tilbage til standardpositurer.
- Genererede forberegnings-Controllers ligger i én fil pr. scene-GUID og avatar. Referencer delt med kopier, andre scener eller Prefab adskilles før opdatering.
- Build bruger NDMF-midlertidige assets og øger ikke antallet af genererede redigeringsfiler.
- Genererede data kontrolleres ved sceneåbning og lagring. Ugemte ændringer, Undo/Redo og eksterne referencer bevares; kun tydeligt ejede ubrugte filer flyttes til papirkurven.
- Rotation, justeringsanimation og afspilningsposition for importerede bevægelser anvendes. Rotation, RootT/RootQ og Humanoid-justering deler behandling med almindelige positurer.
- Indlejrede BlendTree-justeringer kopieres til importmålet, så originalbevægelse og gangblanding bevares.
- Afspilningsposition for kun stående udfoldes til en statisk positur ved original billedfrekvens uden at stoppe gangafspilning.

## [3.1.0-alpha.2] - Lukket test (2026-10-26)

### Rettelser og ændringer

- Fototilstand og Gulvhøjde korrigerer også standard-/egne bevægelser uden valgt værktøjspositur.
- Gulvhøjde udvidet til 3m op/ned: 50% er oprindelig højde og standard, 0% er 3m ned og 100% er 3m op.
- Rettet ændring af kilde-BlendTree ved overskrivning af kun stående.
- Positurer uden IK-regler bruger manuel korrektion uden unødige genereringsadvarsler.
- Rettet blandede justeringskladder for ens navne og oversete bevægelsesændringer i samme asset.
- Rettet ugyldigt startpositurnummer, som valgte en anden startpositur.
- AnimatorOverrideController uden støtte giver vejledning i stedet for undtagelse ved import.
- Udtrykkeligt deaktiveret Vend dig bevares fra ældre forudindstillinger.
- Funktionsikoner tydeligere i lyst Editor-tema.

Kontrol af synspunkt og erstattede standardbevægelser i VRChat-klienten pågår.

## [3.1.0-alpha.1] - Før offentlig udgivelse

### Tilføjet

- Tilføjet til/fra pr. funktion og ExpressionParameters-forbrug.
- Tilføjet Fototilstand til fremadflytning og rotation.
- Tilføjet Fototilstand-synkronisering: kun lokalt 0 bit, synkroniseret 16 bit.
- Tilføjet valg om at holde eget avatarhoved synligt i Fototilstand.
- Tilføjet Gulvhøjde til hele kroppen inklusive hovedet, 3m op/ned. 50% er oprindelig højde og standard, 0% er 3m ned og 100% er 3m op.
- Tilføjet Vend dig via hovedhældning og animation pr. positur.
- Tilføjet vejrtrækning med Svag, Middel, Stærk, Hurtig og Egen.
- Vejrtrækningsbevægelse og til/fra-menu kan vælges separat: bevægelse 0 bit, synkroniseret til/fra 1 bit.
- Tilføjet stop af VRChats svajen i stilstand.
- Tilføjet reduceret forvrængning fra hovedrotation.
- Tilføjet automatisk lemjustering (IK) efter kropsbygning og til/fra for avatar og positur.
- Tilføjet ”Indarbejd IK i justeringer” til at gemme IK-resultat i justeringsanimation.
- Tilføjet avatarspecifik korrektion, beskyttelse mod bagudbøjede knæ og mindste bøjevinkel.
- Tilføjet let Scene-forhåndsvisning fra listen.
- Tilføjet kategorifaner, søgning på tværs, massetilføjelse og målplacering ved omarrangering.
- Produktets og fællessystemets historik kan vises i Inspector.

### Ændret

- Hurtigere forudindstillinger forkorter ventetid ved tilføjelse og listevisning.
- Tilføjelse, ændring og sletning af forudindstillinger opdaterer listen automatisk.
- Inspector opdelt i Funktioner, Positurer og Avataropsætning.
- Tilføjet beskrivelser og ikoner med ensartet åbning af detaljer.
- Vejrtrækningsdetaljer flyttet til funktioner og forudindstillinger til bunden af Avataropsætning.
- Egne bevægelser og automatisk import af oprindelige positurer er separate indstillinger.
- Færre dublerede helkropsanimationer til Fodhøjde.
- Positurbilledopdatering er en knap med bekræftelse.
- Advarselsvisning samlet under Kontrollér indstillinger.
- Nye særlige 8bit-Prefab afskaffet til fordel for funktionsvalg i almindelige Prefab; eksisterende referencer bevares.
- Mindste VRChat Avatars SDK-version ændret til 3.10.4.

### Rettet

- Standard-/egne bevægelser uden valgt positur korrigeres også af Fototilstand og Gulvhøjde.
- Rettet ændret kilde-BlendTree ved overskrivning af kun stående.
- Uden gyldig IK-regel bruges manuel justering, og unødige IK-advarsler undgås.
- Rettet blandede justeringer for ens navne og manglende ny generering ved bevægelsesskift i samme asset.
- Et deaktiveret startpositurnummer vælger ikke længere en anden positur, der genbruger nummeret.
- Import af oprindelige positurer viser vejledning i stedet for undtagelse for ikke-understøttet AnimatorOverrideController.
- Udtrykkeligt deaktiverede vendinger bevares fra ældre forudindstillinger.
- Bedre ikonbaggrund i Inspector gør funktioner tydelige i lyst Editor-tema.

- Rettet manglende ikoner for Vend dig, Gulvhøjde og Fototilstand ved avatartilføjelse.
- Rettet mistede vendeindstillinger fra ældre forudindstillinger.
- Rettet flytning af navneinput til anden positur ved åbning af andre detaljer.
- Rettet lukkede detaljer ved omarrangering samt Undo/Redo for indstillingsændringer.
- Rettet overlappende originalavatar og dobbelt placering i forhåndsvisning.
- Rettet forhåndsvisningsfejl med manglende komponenter.
- Rettet forkert IK-retning/placering af lemmer ved forskellig knogleretning og skala.
- Rettet advarsler og forberegningsstatus, der ikke opdateredes straks efter ændringer.
- Rettet genbrug af gammel forberegning efter IK-ændring.
- Rettet buildfejl ved generering af ekstra funktioner i visse opsætninger.

## [3.0.16] - 2026-09-14
- Mindste NDMF-version hævet til 1.14.0, fordi API’et `VirtualAnimatorController.SetParameter` bruges.

## [3.0.15] - 2026-09-13
- Rettet store ændringer af kropsposition og knæbøjning ved skift af nakkelås i rygliggende på avatarer med ændret Hips-skala og FloorAdjuster.

## [3.0.14] - 2026-09-09
- Rettet manglende Gestus fra-menu fra det andet positurværktøj på samme avatar.
- Rettet USSPS_Locomotion, der kunne gå tilbage til Standing trods valgt positur som SleepDown.
- Rettet forkert højde og X/Z-position med FloorAdjuster, inklusive behandlingsrækkefølgen i MA- og AAO-versionerne.
- Automatisk gendannelse til standard-PosingSystem_Locomotion ved slettet forberegnet AnimatorController i Generated.
- Rettet buildfejl uden stående positurer.
- Forudindstillinger sorteres efter avatarnavn.

## [3.0.13] - 2026-09-04
- Rettet ustabil tilbagevenden til stående i VR, hvis man rejste sig straks efter begyndende hug, hvilket skabte en selvovergang til stående.

## [3.0.12] - 2026-09-04
- Rettet falsk registrering af ændrede indstillinger ved NDMF-build uden tidligere forberegning.
- Rettet `AddAssetToSameFile`-fejl ved tilføjelse af genererede assets til midlertidig AnimatorController under NDMF-build.

## [3.0.11] - 2026-08-31
- Rettet mislykket behandling, når forberegningsavatarens Scene blev ugyldig i NDMF 1.14.7 eller nyere.
- Rettet `MissingReferenceException`, når NDMF-fejlvisning refererede til en destrueret LocalizationAsset.

## [3.0.10] - 2026-08-29
- Forudindstillingsassets indlæses først ved åbning af valgvinduet; cache genbruges ved uændret GUID-fortegnelse.
- Hierarchy-advarsels-/fejlikoner genberegnes kun ved ændring, og produktmenuers assetsøgning bruger fælles cache. Mindsker Editor-frysninger med få sekunders mellemrum i scener med mange værktøjer.
- Rettet `ArgumentException` ved dobbelte parameterværdier i forberegning af flere positurværktøjer på samme avatar.

## [3.0.9] - 2026-08-26
- Forhindret NullReferenceException, når VRCAvatarDescriptor ikke fås fra PosingSystem under konvertering, med vejledning om nødvendige buildlogs.
- Rettet `Avatar is null`, når senere forberegning/build genbrugte forhåndsvisning af en midlertidig Avatar oprettet/slettet af NDMF. Konvertering adskilt fra forhåndsvisningscache, og navnekonflikter mellem midlertidige NDMF-assets forhindret.
- Rettet en forhåndsvisningsreference, der ikke blev gemt fra Prefab ”可愛いポーズ”, som ophobede skjulte avatarer. Forhåndsvisninger udelukkes fra scenelagring; gamle ryddes ved sceneindlæsning, overgang til Play og scriptgenindlæsning.

## [3.0.8] - 2026-08-18
- Rettet Unity Assertion og risiko for ugyldige positurdata ved ny højdekorrigering af forberegnede bevægelser med eksempelvis FloorAdjuster.
- Sikrere højdemåling, som ikke påvirker originalavataren eller andre værktøjers AnimationMode.

## [3.0.7] - 2026-08-12
- Rettet forskudt synspunkt og unormal knæbøjning på ryggen sammen med højdeværktøjer som FloorAdjuster.
- Rettet fejl med PosingSystem uden for avataren (tak PancakeTorto1se).
- Rettet fortsat behandling efter mislykket avatarupload, som gav fejl.
- Rettet falsk indstillingsændring straks efter forberegning.
- Forbedret automatisk import af bevægelsesanimationer.
- Advarsel ved visse særlige avatarrigge.
- Tilføjet ændringsbekræftelse og spejling af justeringsværdier i animationsjustering (tak kraihd).
- Tilføjet vejledning ved fejl i andre værktøjer og kontrol af fejlfølsomme steder.

## [3.0.6] - 2026-03-17
- Rettet stærkt forvrængede positurer på visse avatarer med egen oprindelig positurstyring.

## [3.0.5] - 2026-01-31
- Rettet Unity-nedbrud med visse ExpressionMenus.
- Rettet avatarfejl med integrations-Prefab for ごろ寝EX (tak あずき).
- Rettet forkert rotation ved sammenlægning af justeringsanimationer.

## [3.0.4] - 2026-01-11
- Forbedret visse handlinger med avatarer i Prefabs.
- Tilføjet licenssletning.
- Rettet mange positurer med forkert nakke.
- Inspector åbner lidt hurtigere.
- Ikoner genereres også under forberegning; tekst på avataropdateringsknap ændret.
- Advarsel skjules, hvis forberegning aldrig er kørt, da mange sandsynligvis ikke bruger den.
- Unødvendige ressourcer fjernet.
- Rettet fingre, som ikke kunne justeres.

## [3.0.3] - 2026-01-04
- Rettet anvendelse af forkert forudindstilling i forhold til valget (tak あずき).

## [3.0.2] - 2026-01-02
- Understøttelse af Unitys mørke tema.
- Rettet forvrænget positur ved rotation i animationsjustering.
- Genererede menuikoners størrelse ændret og komprimering aktiveret; tilføjet mulighed for endnu mindre ikoner.
- Genindført sporingsintegration og automatisk import af avatarrørelser, som var fjernet i 3.0.0.

## [3.0.1] - 2025-12-29
- Rettet fejl i standardbevægelsesindstillinger.
- Rettet avatarpositurer, som forvrængedes af sig selv.

## [3.0.0] - 2025-12-28
- Tilføjet forberegning.
- Tilføjet animationsjustering.
- Tilføjet forudindstillinger.

## [2.2.5] - 2025-05-08
- Løst kompatibilitetsproblemer med visse værktøjer.

## [2.2.4] - 2025-04-04
- Rettet manglende positurskift med visse avatarer og ModularAvatar-versioner.

## [2.2.3] - 2025-03-13
- Rettet forkerte bevægelser på visse avatarer, eksempelvis hop med 森羅.
- Rettet lejlighedsvis forkert standardværdi for Gestus fra.

## [2.2.2] - 2025-03-06
- Rettet fejl i visse miljøer.

## [2.2.1] - 2025-02-05
- Rettet Unity-nedbrud.
- Version tilføjet til værktøjsnavn i NDMF Console.

## [2.2.0] - 2025-02-02
- Tilføjet valg om at slå gestus fra og bruge animationens håndform.

## [2.1.6] - 2025-02-02
- Rettet ødelagte positurer med visse andre værktøjer.
- Rettet indstillingsafhængige fejl.

## [2.1.5] - 2024-12-10
- Løst konflikter med visse værktøjer.
- Tilføjet knap til fjernelse af Unitypackage-versionen.

## [2.1.4] - 2024-12-08
- Rettet fejl på visse avatarer.
- Rettet ubrugelig fodlås ved værktøjs-/avatarkonflikter.
- Rettet avatarpositur, som vendte tilbage til VRC-standard på skrivebordet.

## [2.1.3] - 2024-12-01
- Rettet manglende positurskift sammen med avatarer/værktøjer, der bruger forkert VRMode-type.
- Tilføjet NDMF-Console-visning af værktøjskonflikter på grund af forskellige parametertyper.

## [2.1.2] - 2024-12-01
- Tilføjet NDMF-Console-forklaring, når andre værktøjers fejl medfører Unisaki Posing System-fejl ved build.
- Rettet buildfejl på visse avatarer.
- Forbedret adfærd lige efter avatarindlæsning.
- Avatarens oprindelige bevægelsesbehandling fjernes, fordi den kan forhindre funktionen på visse avatarer.

## [2.1.1] - 2024-11-20
- Rettet MergeAnimator-relaterede fejl i PosingOverride.

## [2.1.0] - 2024-11-20
- Løst fødder/hofter under jorden på skrivebordet, så alle positurer kan vises korrekt.
- Tilføjet positurskift uafhængigt af hovedhøjde.
- Tilføjet tilstand uden ikongenerering til Quest-upload.
- Tilføjet flere advarsler ved avatarproblemer.
- Løst konflikter mellem låse og AFK eller andre værktøjers armlås.
- Tilføjet automatisk nakkelås på ryggen.

## [2.0.0] - 2024-11-12
- Udgivet VPM/VCC-version.
- Ændret værktøjsnavn ved fejl #1.
- Tilføjet brugsbetingelser #5.
