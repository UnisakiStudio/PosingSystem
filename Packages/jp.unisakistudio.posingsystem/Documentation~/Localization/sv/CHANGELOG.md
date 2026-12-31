# Ändringshistorik

## [3.3.8] - 2026-12-31

- I VR reser sig avataren inte längre ett ögonblick vid byte av ställning om en tidigare vald pose inte längre finns i menyn, till exempel efter att den inaktiverats.
- Om det inte går att avgöra var de genererade filerna ska sparas försöker förberäkningen inte längre spara eller flytta dem med en tom sökväg.

## [3.3.7] - 2026-12-27

- I skrivbordsläget reser sig avataren inte längre ett ögonblick vid snabba byten från hukande till liggande.
- Åtgärdade ett fel som gjorde att avataren satt kvar på huk i stället för att lägga sig vid vissa höjdgränser.
- Ett fel när Unity skapar ett fönster identifieras nu så att inget nytt försök görs att öppna en dialogruta.
- Med Avatar Optimizer tas oförändrade miniatyrbilder av poser inte längre om varje gång.
- Ett fel som kunde göra att osparade meshobjekt, material eller texturer på avataren försvann när miniatyrbilderna för poser uppdaterades igen har åtgärdats.
- Om du använder VRCFury version 1.1559.0 till och med 1.1561.0 tillsammans med Avatar Optimizer visas nu ett meddelande före förberäkning eller uppdatering av poseminiatyrer. Det varnar för att bearbetningen kan ta längre tid och visar hur du uppdaterar VRCFury.

## [3.3.6] - 2026-12-23

- Det automatiska huvudlåset släpper nu när du reser dig från ryggläge, stänger av automatisk låsning eller när villkoren för upplåsning vid rullning är uppfyllda. Manuell låsning behålls.
- Den sparade inställningen för ”Gester av” skrivs inte längre över vid start.
- Avataren blir inte längre liggande om du reser dig från en djup sittställning eller från liggande läge och samtidigt ändrar den ursprungliga posen.
- Avataren ställer sig inte längre upp ett ögonblick när du avmarkerar en sittande eller liggande pose.
- I skrivbordsläget ser du och andra nu samma kroppsställning när du är nära höjdgränsen.
- Om du väljer en pose i magläge och aktiverar ”Ignorera huvudhöjd” intar avataren inte längre den liggande standardposen först.
- Om du ligger på rygg och hoppar samtidigt som du rör dig i sidled i en viss riktning vänder sig avataren inte längre oavsiktligt till magläge.
- När kroppsställningen är låst med ”Ignorera huvudhöjd” kan du nu använda genvägen för att avmarkera en pose och välja den igen även efter att du har stängt mappen.
- Om du har kontakt med marken och den motsatta posen redan är vald när du avmarkerar den aktuella posen växlar du direkt mellan ryggläge och magläge utan att gå via den liggande standardposen.
- Åtgärdade ett problem där förinställningar som skapats med ett verktyg i en avatarprefab kunde saknas i en annan prefab eller visas för fel verktyg.
- Åtgärdade ett fel i Inspector som kunde uppstå när det valda verktyget togs bort eller inte längre var tillgängligt.

## [3.3.5] - 2026-12-18

- Om MA Parameters saknas i en annan poskonfiguration på samma avatar ser du nu före förberäkningen vilken konfiguration det gäller.
- Om alla animeringsfält för standardposerna är tomma får du nu före genereringen veta hur du återställer referenserna till animeringarna under ”Kontrollera inställningar”.
- Vi har lagt till anvisningar och diagnostikinformation för de fall då Unity inte kan öppna ett fönster när poseminiatyrerna uppdateras.

## [3.3.4] - 2026-12-17

- När du flyttar eller kopierar en pose utanför den ursprungliga gruppen kan du nu välja den utan att öppna en extra undermeny. Öppna som tidigare menyn för den grupp du vill låsa med ”Ignorera huvudhöjd”.
- Vi har avvecklat integrationerna med andra produkter och tagit bort ”Produktintegrationer” från Unity-menyn.
- Om en standardpose saknar animering kan du nu återställa referensen under ”Kontrollera inställningar”.

## [3.3.3] - 2026-12-14

- Unity låser sig kortare tid när du sparar eller ändrar inställningar i scener med många gamla genererade filer. Vid upprepad förberäkning hoppas steg med oförändrade indata över.
- Åtgärdade ett fel där posbilder försvann när en avatar duplicerades eller en bildtagning misslyckades. Inaktiverade poser skriver inte längre över andra bilder. Om det inte går att spara skapas data på nytt vid nästa bygge.
- Motstridiga ersättningar i Modular Avatar och det inkompatibla verktyget Kawaii Sitting upptäcks i förväg. Olika parametertyper ger en varning med en knapp för att rätta inställningar som stöds. PS036 visar felkoder och orsaker när NDMF anger dem.

## [3.3.2] - 2026-12-04

- Åtgärdade automatisk huvudlåsning vid vändning och menyplaceringen för poser som bytt namn eller har samma namn. Förbättrade varningar vid rörelseimport och rensningen efter installation.

## [3.3.1] - 2026-12-01

- I inställningskontrollen kan du stänga av Auto-Footsteps eller starta en förberäkning. Saknade avatar- och menyreferenser, problem med inställningarna för att vända sig och kompileringsfel visas före bygget. Externa verktyg namnges när felkällan är känd.

## [3.3.0] - 2026-11-30

- Redigera cirkelmenyn och skapa mappar

- Samma objekt kan placeras i flera menyer. Om du drar den sista kopian till papperskorgen stängs motsvarande funktion av. Slå på den igen på funktionsfliken för att återställa objektet.

## [3.2.1] - 2026-11-25

- Den automatiska riktningsjusteringen av sidoposen vid generering av vändningar har tagits bort. Orienteringen från källanimationen bevaras. Uppdatera befintliga förberäkningar.

- Fothöjd 8 → 0 bit, Golvhöjd 8 → 0 bit, Vänd dig 10 → 1 bit. Varje klient beräknar huvudets lutning. Endast om rullningen faktiskt är aktiv synkroniseras. När nacken låses upp återställs den ursprungliga inställningen.

- Åtgärdade ett problem där av/på-reglagen i avatarens egen meny slutade fungera och ansiktsuttryck som ändrats med handgester inte återgick till det normala när Håll huvudet synligt i Fotoläge var aktiverat. Det inträffade på avatarer med Write Defaults påslaget.
- Åtgärdade ett problem där enbart tillägget av posverktyget kunde få av/på-reglagen i avatarens egen meny att sluta fungera eller hindra ansiktsuttryck från att återgå till det normala. Det inträffade på avatarer där Write Defaults påslaget och avslaget blandas.

## [3.2.0] - 2026-11-22

### Tillagt

- Inspector, redigeringsåtgärder, installationsdialoger, standardposnamn och genererade VRChat-menyer kan visas på 30 språk.
- Språkvalet för Inspector och spelmenyn är gemensamt. Datorns språk används först, och det senaste valet återanvänds i andra projekt för samma OS-användare.
- README, ändringshistorik och offlineanvisningar kan öppnas på valt språk.
- Visningsnamn för 128 standardposer och funktionsbeskrivningar har tagits fram med befintlig terminologi.

### Ändrat

- När poser inte kan genereras på grund av ett kompileringsfel (PS050) anger meddelandet nu vilket verktyg felet uppstår i. Felen visas även direkt efter att Unity har startats om och när visningen i Console är filtrerad.
- Uppdateringen av förberäkningen går snabbare. Ju fler poser som använder ”Vänd dig”, desto större effekt.
- När en funktionsbeskrivning på japanska eller kinesiska radbryts börjar en rad inte längre med punkt eller komma.
- När poseminiatyrerna inte kan uppdateras på grund av ett fel i ett annat verktyg (PS036) anger meddelandet nu vilket verktyg felet uppstår i och visar felet.
- Åtgärdade ett problem där en förberäkning som redan var aktuell kunde begära uppdatering igen varje gång Unity startades om. Det inträffade när ”Använd ursprungliga stående, hukande och magposer” var aktiverat för en avatar med en egen Controller i Base-lagret.
- Åtgärdat att kläder och hår monterade med MA Merge Armature stannade på sin ursprungliga plats vid redigering eller förhandsvisning av poser. De följer nu förhandsvisningsposen medan originalavatarens inställningar och placering bevaras.
- Åtgärdat att huvudets position hamnade fel i ryggläge och liknande poser på avatarer med ändrad total skala eller med MA Floor Adjuster, vilket kunde göra att benen blev helt utsträckta i VRChat. Samma sak hände med poser som ändrats i animationsjustering och med vissa egna poser.
- Åtgärdade ett problem där skripten i Unisaki Posing System gav ett kompileringsfel (CS1061) i projekt med en Modular Avatar-version äldre än 1.17.0, så att poseverktygen inte gick att använda.
- Åtgärdade ett problem där förberäkningen eller avatarbygget stoppades med ”RootT-förflyttningen för huvudcentrering när du vänder dig kunde inte mätas” när huvudets position inte kunde mätas för en pose som använder Vänd dig. Sådana poser fortsätter nu utan korrigering av huvudets position, och en varning visas i Console.
- Åtgärdade ett problem där avataren låg kvar i liggande pose fast du stod, om du vände dig med ett hopp när du låg och reste dig direkt efteråt, innan du landade. Den återgick inte förrän du lade dig igen. Använder du förberäkning, klicka Uppdatera förberäkning.
- Åtgärdade ett problem där benen inte längre fick posens form om du satt på en stol eller liknande i en värld bara några sekunder och reste dig, och det återgick inte förrän du bytte pose. Åtgärdade också att synvinkeln i skrivbordsläge inte längre stämde med posen efter att du rest dig från en stol.
- Åtgärdade ett problem där ”Återställ avataren till T-pose” även återställde kroppsbyggnaden som justerats med skelettbenens skala eller position, och till och med själva avatarens position, rotation och skala, till originalmodellens värden. Kroppsbyggnad och placering behålls nu som de är; bara posen återställs.

### Kompatibilitet

- Befintliga avatarinställningar, egna namn, assetreferenser, parameteridentifierare och licensens lagringssätt bevaras.
- De angivna versionskraven motsvarar nu de versioner som har bekräftats fungera. Modular Avatar 1.16.2 eller senare och NDMF 1.14.8 eller senare krävs. Använder du äldre versioner, uppdatera dem tillsammans i ALCOM / VCC.

## [3.1.4] - 2026-11-11

- Åtgärdat att avatarspecifika animationer för hukande och magläge inte tillämpades, så att VRChats standardposer användes i stället. Det gäller både automatisk import och manuella tilldelningar.
- Åtgärdat att hår, glasögon och andra delar monterade med MA Bone Proxy stannade på sin ursprungliga plats vid redigering eller förhandsvisning av poser. De följer nu förhandsvisningsposen medan originalavatarens inställningar och placering bevaras.
- Åtgärdat fel i posekorrigering baserad på synvinkelns position vid bildtagning av poser som ”仰向け寝_お疲れ”. Bilderna använder en animation med de pose- och golvkorrigeringar som tillämpas vid bygge.

Uppdatera Unisaki Posing System till 3.1.4 i ALCOM / VCC. Kawaii Posing 3.1.2 och Cool Posing 1.1.0 kan användas vidare utan ändringar. Om du använde förberäkning trycker du på ”Uppdatera förberäkning” efter uppdateringen, sparar scenen och bygger och laddar upp avataren igen.

## [3.1.3] - 2026-11-09

- ”Uppdatera poseminiatyrer” och förberäkning på en duplicerad avatar tar inte längre bort originalavatarens posebilder.
- Åtgärdat att ”Inställningar ändrade” visades efter enbart ny bildtagning om förberäkningen hade gjorts före scenens första sparning eller i redigeringsläget för Prefab.
- Åtgärdat att förberäkningen kunde avbrytas mitt i om posedata från en tidigare förberäkning fanns kvar.
- Lättare öppning av listan när posebilder ännu saknas. Även väntan som låste Unity tills paketinformationen hämtats vid start av förberäkning eller bygge har setts över.
- Redigeringsinställningar för poseverktyg som är inaktiverade i avataren tas nu också bort vid PC- och Android-byggen.
- ”Fråga om det här felet” kan nu ta med senare diagnosnummer och andra uppgifter från Console i utkastet, även om de första felen inte avslöjar orsaken. Vid fel i klippinställningarna för ”Vänd dig” innehåller utkastet också punkter att kontrollera.

Uppdatera Unisaki Posing System till 3.1.3 i ALCOM / VCC. Kawaii Posing 3.1.2 och Cool Posing 1.1.0 kan användas vidare utan ändringar. Eftersom produkterna anger en äldre version av det gemensamma systemet kan en konfliktbekräftelse visas under uppdateringen. Om du använde förberäkning trycker du på ”Uppdatera förberäkning” efter uppdateringen, sparar scenen och bygger och laddar upp avataren igen.

## [3.1.2] - 2026-11-09

- Åtgärdat att ansiktet fortsatte peka uppåt efter uppresning från magläge med ”Minska förvrängning från huvudrotation” aktiverat.
- Huvudlås kan åter växlas via EX-menyns ”Inställningar → Automatiskt huvudlås i ryggläge” även med ”Fothöjd” avstängt. Poster som försvann i 3.1.0 eller 3.1.1 återkommer när avataren byggs efter uppdateringen.
- ”Uppdatera förberäkning” fungerar nu även om själva avataren är avmarkerad i Unity.
- Åtgärdat att posegenerering kunde misslyckas efter uppdatering när en äldre gemensam pose-Controller fanns kvar i Assets. Egna redigeringar av Controller-inställningar bevaras.
- Om verktyget eller dess förälder är inaktiverat och den gemensamma pose-Animatorn inte kan användas visas namnet. Öppna objektet via ”Kontrollera inställningar → Välj mål”.
- När förberäkningen visar ändrade inställningar kan skillnader mot föregående sparning ses via ”Detaljer → Kontrollera ändringar sedan sparning”.
- När skriptfel stoppar bygget (PS050) visas upp till 5 ursprungliga fel som Unity upptäckt. Via funktionen för att fråga om felet kan du granska, redigera och skicka ett utkast med Unity-/verktygsversioner och felnummer.

Om du använde förberäkning: tryck på ”Uppdatera förberäkning” efter uppdateringen, spara scenen och bygg och ladda upp avataren igen.

## [3.1.1] - 2026-11-08

- Aktiverade ”Golvhöjd” och ”Vänd dig” visas under ”Inställningar” i VRChats EX-meny även när ”Spegla” är avstängt.
- Rätt vändningar bevaras för ”Ben utsträckta”, ”Avslappnad” och ”Ett knä upp” även efter omordning, borttagning eller namnbyte i äldre versioner. Detta gäller också efter fullständig Unpack om ursprungsposen kan identifieras. Egna poser, uttryckligen avstängd vändning och utbytta sidrörelser bevaras.
- Åtgärdat ett kort magläge när avataren väljs i VRChat och ett kort ryggläge vid hopp med enbart magposer valda. Hoppväxling kan stängas av under ”Funktioner → Praktiska funktioner → Växla liggande poser genom att hoppa”. Den är på som standard.
- Om referensen till gemensam pose-Animator Controller försvinner efter uppdatering visas en varning och den återskapas från inställningarna när det är möjligt. Referenser som delas av flera avatarer bevaras.
- Vid kompileringsfel i projektet stoppas bygget med orsaksinformation i början. Automatisk städning av genererade Controllers pausas medan skriptfel hindrar referenskontroll.
- Det officiella Prefab prioriteras vid tillägg även om ett annat Prefab med samma produktnamn finns i projektet. Förberäkning kan också fortsätta om endast radsluten i den gemensamma Controllern skiljer sig.
- Write Defaults för FX-lager som poseverktyget lägger till, exempelvis golvhöjd, följer nu avatarens inställning.

Om du använde förberäkning: tryck på ”Uppdatera förberäkning” på verktyget i scenen efter uppdateringen, spara scenen och bygg och ladda upp avataren igen.

## [3.1.0] - 2026-11-07

- Tillagt automatisk lemanpassning (IK) efter kroppsbyggnad för stödda poser, avatarspecifik korrigering och skydd mot bakåtböjda knän.
- Avatarens position och riktning kan justeras i Fotoläge. Synkronisering och visning av det egna huvudet kan väljas.
- ”Golvhöjd” flyttar hela kroppen upp till 3m uppåt eller nedåt och kan användas separat från ”Fothöjd”.
- Tillagt andningsrörelser, avstängning av standardsvajning och korrigering av förvrängning från huvudrotation.
- Inspector visar valda funktioner och parameteranvändning. Possökning, massimport, omordning och enkel förhandsvisning i Scene stöds.
- Snabbare växling mellan stående, hukande och sittande i skrivbordsläge.
- Förbättrade förberäkningsvarningar efter ändringar, scrollprestanda i Inspector och långa stopp vid städning av genererade data.
- Åtgärdat onödiga uppdateringsvarningar och omgenerering vid uppladdning med automatisk import aktiverad och oförändrade inställningar. Importresultat tillämpas på den genererade avataren utan att ändra originalobjektets importinställningar.
- Tillagt Vänd dig genom huvudlutning och rörelseinställningar per pose.
- Förbättrat överföring av vändningsinställningar från äldre förinställningar, import av egna rörelser och hantering av genererade assets.

## [3.1.0-beta.2] - Öppen beta (2026-11-05)

- IK:s längdreferens stöder nu fast längd och höjdskillnad (Y) respektive djupskillnad (Z) mellan Head och Viewpoint.
- Inspector-varningar visas även till vänster om objektnamn i Hierarchy, inklusive utebliven förberäkning, ändrade inställningar och aktuella varningar vid rörelseimport eller förinställningsåtgärder.
- Åtgärdat långa Unity-stopp när automatisk städning, exempelvis vid scenöppning, läste in genererade Controllers från andra scener.
- Ändrade poser eller funktioner raderar inte längre förberäkningshistoriken. Ändrade inställningar efter förberäkning visas i stället för att den aldrig körts, och Hierarchy visar uppdateringsvarning.
- Jämförelseresultat delas mellan Inspector och Hierarchy för att minska scrollbelastning när inställningar och refererade assets är oförändrade. Vid bygge utförs jämförelsen fortfarande varje gång.

## [3.1.0-beta.1] - Öppen beta (2026-11-04)

- Normal poseväxling i skrivbordsläge använder nu en utvärdering. Detta gäller vanliga byggen och förberäkning; VR och särskilda villkor använder tidigare väg.
- Förberäkningar från alpha.3 eller äldre identifieras som uppdateringskrävande.
- Synvinkeln bevaras vid ändrad golvhöjd i Fotoläge, och den senaste golvhöjden återställs när Fotoläge avslutas.

- Automatisk import identifierar nu rörelser endast vid generering och lägger inte till eller ändrar manuella importinställningar vid förberäkning/bygge.
- På/av för automatisk import, Base-ändringar och borttagna manuella val påverkar omgenerering. Manuella val och justeringar som delas av flera produkter bevaras, och äldre importerade rörelser återställs till standardposer.
- Genererade förberäknings-Controllers hanteras i en fil per scen-GUID och avatar. Referenser som delas med kopior, andra scener eller Prefab separeras före uppdatering.
- Byggen använder NDMF:s tillfälliga assethantering och skapar inte fler genererade redigeringsfiler.
- Genererade data kontrolleras vid scenöppning och sparning. Osparade ändringar, Undo/Redo och externa referenser bevaras; endast tydligt ägda oanvända filer flyttas till papperskorgen.
- Rotation, justeringsanimation och uppspelningsposition för importerade rörelser tillämpas. Rotation, RootT/RootQ och Humanoid-justering använder samma hantering som vanliga poser.
- Justeringar av nästlade BlendTree kopieras för importmålet så att ursprungsrörelsen och gångens blandningsinställningar bevaras.
- Uppspelningsposition för endast stående utvecklas till en stillbildspose med ursprunglig bildfrekvens utan att stoppa gångens uppspelning.

## [3.1.0-alpha.2] - Slutet test (2026-10-26)

### Rättningar och ändringar

- Fotoläge och golvhöjd korrigerar även standardrörelser och egna rörelser när ingen verktygspose är vald.
- Golvhöjd utökad till 3m uppåt/nedåt: 50% är ursprungshöjd och standardvärde, 0% är 3m ned och 100% är 3m upp.
- Åtgärdat ändring av ursprungligt BlendTree vid överskrivning av endast stående.
- Poser utan IK-regler använder manuell korrigering utan onödiga genereringsvarningar.
- Åtgärdat sammanblandade justeringsutkast för likadana posnamn och missade rörelseändringar i samma asset.
- Åtgärdat att ett ogiltigt startposnummer kunde välja en annan startpose.
- Import av AnimatorOverrideController som inte stöds visar vägledning i stället för ett undantag.
- Uttryckligen avstängt Vänd dig bevaras när äldre förinställningar tillämpas.
- Funktionsikoner är tydligare i det ljusa Editor-temat.

Kontroll av synvinkel och ersatta standardrörelser i VRChat-klienten pågår fortfarande.

## [3.1.0-alpha.1] - Före offentlig utgivning

### Tillagt

- Tillagt på/av per funktion och visning av ExpressionParameters-användning.
- Tillagt Fotoläge för förflyttning framåt och rotation av avataren.
- Tillagt val av Fotoläge-synkronisering: endast lokalt använder 0 bit och synkronisering använder 16 bit.
- Tillagt möjlighet att behålla det egna avatarhuvudet synligt i Fotoläge.
- Tillagt ”Golvhöjd” för hela kroppen inklusive huvudet, 3m uppåt/nedåt. 50% är ursprungshöjd och standardvärde, 0% är 3m ned och 100% är 3m upp.
- Tillagt Vänd dig genom huvudlutning och animationsinställningar per pose.
- Tillagt andningsrörelser med Svag, Medel, Stark, Snabb och Egen.
- Andningsrörelser och på/av-meny i spelet kan väljas separat. Enbart rörelse använder 0 bit; på/av-synkronisering använder 1 bit.
- Tillagt avstängning av VRChats vanliga stillastående svajning.
- Tillagt korrigering av förvrängning från huvudrotation.
- Tillagt automatisk lemanpassning (IK) efter kroppsbyggnad och på/av för hela avataren eller enskilda poser.
- Tillagt ”Baka in IK i justeringar” för att spara IK-resultat i en justeringsanimation.
- Tillagt avatarspecifik posekorrigering, skydd mot bakåtböjda knän och minsta böjvinkel.
- Tillagt enkel förhandsvisning i Scene från poslistan.
- Tillagt kategoriflikar, sökning över kategorier, massimport av animationer och val av målposition vid omordning.
- Produktens och det gemensamma systemets ändringshistorik kan visas i Inspector.

### Ändrat

- Snabbare inläsning av förinställningar minskar väntetiden vid tillägg av verktyg och visning av listan.
- Tillägg, ändringar och borttagningar av förinställningar återspeglas automatiskt i listan.
- Inspector indelad i tre flikar: ”Funktioner”, ”Poser” och ”Avatarinställningar”.
- Inställningar har beskrivningar och ikoner, och utfällbara detaljer är enhetliga.
- Andningsdetaljer flyttade till funktionsinställningar och förinställningar till slutet av Avatarinställningar.
- Manuellt angivna egna rörelser och automatisk import av avatarens ursprungliga poser är separata inställningar.
- Färre dubblerade helkroppsanimationer för fothöjd.
- Uppdatering av posebilder är en knapp med bekräftelsedialog.
- Varningsvisning samlad under ”Kontrollera inställningar”.
- Nya särskilda 8bit-Prefab har tagits bort till förmån för funktionsval i vanliga Prefab. Befintliga referenser bevaras.
- Lägsta version av VRChat Avatars SDK ändrad till 3.10.4.

### Rättat

- Fotoläge och golvhöjd korrigerar även vanliga och egna rörelser när ingen verktygspose är vald.
- Åtgärdat att ursprungligt BlendTree ändrades när endast stående skrevs över.
- Poser utan giltiga IK-regler använder manuell justering utan onödiga IK-varningar.
- Åtgärdat sammanblandning av justeringar för poser med samma namn och utebliven omgenerering när en rörelse byttes inom samma asset.
- Ett inaktiverat startposnummer väljer inte längre en annan pose som återanvänder numret.
- Import av ursprungliga poser visar vägledning i stället för undantag vid AnimatorOverrideController som inte stöds.
- Uttryckligen avstängda vändningsinställningar bevaras från äldre förinställningar.
- Förbättrad bakgrund för Inspector-ikoner så att de kan urskiljas även i det ljusa Editor-temat.

- Åtgärdat saknade ikoner för Vänd dig, Golvhöjd och Fotoläge när verktyget läggs till i avataren.
- Åtgärdat förlorade vändningsinställningar för stödda poser från äldre förinställningar.
- Åtgärdat att redigering av posnamn kunde flytta inmatningen till en annan pose när dess detaljer öppnades.
- Åtgärdat stängda detaljer vid omordning och Undo/Redo för inställningsändringar.
- Åtgärdat överlappande originalavatar och dubbelräknad position i förhandsvisningen.
- Åtgärdat förhandsvisningsfel för avatarer med saknade komponenter.
- Åtgärdat felriktade eller förskjutna IK-lemmar vid skillnader i benriktning och skala.
- Åtgärdat utebliven direkt uppdatering av varningar och förberäkningsstatus efter ändringar.
- Åtgärdat återanvändning av gammal förberäkning efter ändrade IK-inställningar.
- Åtgärdat byggfel när tilläggsfunktioner inte kunde genereras i vissa konfigurationer.

## [3.0.16] - 2026-09-14
- Lägsta NDMF-version uppdaterad till 1.14.0 eftersom API:t `VirtualAnimatorController.SetParameter` används.

## [3.0.15] - 2026-09-13
- Åtgärdat kraftiga ändringar av kroppsposition och knäböjning vid växling av nacklås i ryggläge på avatarer med både ändrad Hips-skala och FloorAdjuster.

## [3.0.14] - 2026-09-09
- Åtgärdat att ”Gester av” försvann från det andra och senare poseverktyget på samma avatar.
- Åtgärdat att USSPS_Locomotion ibland återgick till Standing trots en vald pose som SleepDown.
- Åtgärdat fel posehöjd och X/Z-position med FloorAdjuster, med stöd för MA- och AAO-versionernas körordning.
- Automatisk återställning till vanliga PosingSystem_Locomotion om en förberäknad AnimatorController i Generated raderas.
- Åtgärdat byggfel när alla stående poser tagits bort.
- Förinställningslistan sorteras efter avatarnamn.

## [3.0.13] - 2026-09-04
- Åtgärdat instabil återgång till stående i VR när man reste sig direkt efter att ha börjat huka, vilket orsakade en självövergång till stående.

## [3.0.12] - 2026-09-04
- Åtgärdat felaktig klassificering som ändrade inställningar vid NDMF-bygge av ett verktyg utan förberäkning.
- Åtgärdat `AddAssetToSameFile`-fel när genererade assets lades till i en tillfällig AnimatorController under NDMF-bygge.

## [3.0.11] - 2026-08-31
- Åtgärdat misslyckad bearbetning när förberäkningsavatarens Scene blev ogiltig med NDMF 1.14.7 eller senare.
- Åtgärdat `MissingReferenceException` när NDMF:s felvy refererade till en förstörd LocalizationAsset.

## [3.0.10] - 2026-08-29
- Faktiska förinställningsassets läses först när urvalsvyn öppnas, och cache återanvänds om GUID-förteckningen inte ändrats.
- Hierarchys varnings-/felikoner omvärderas endast vid ändringar, och produktmenyernas assetsökningar använder gemensam cache. Förbättrar Editor-frysningar med några sekunders mellanrum i scener med många poseverktyg.
- Åtgärdat `ArgumentException` vid registrering av dubbla parametervärden under förberäkning av flera poseverktyg på samma avatar.

## [3.0.9] - 2026-08-26
- Förhindrar NullReferenceException när VRCAvatarDescriptor inte kan hämtas från PosingSystem under konvertering och hänvisar till byggloggar som behövs för felsökning.
- Åtgärdat `Avatar is null` när senare förberäkning eller bygge återanvände en förhandsvisning av en tillfällig Avatar som NDMF skapat och raderat. Konvertering separerad från förhandsvisningscache, och namnkonflikter mellan tillfälliga NDMF-assets i olika förhandsvisningar förhindras.
- Åtgärdat att förhandsvisningsreferenser för Prefab 「可愛いポーズ」 inte sparades i scenen och att dolda förhandsvisningsavatarer fortsatte samlas. Förhandsvisningar undantas från scensparning och gamla städas vid sceninläsning, övergång till Play och skriptomladdning.

## [3.0.8] - 2026-08-18
- Åtgärdat Unity Assertion och risk för ogiltiga posedata i förberäknade rörelser när höjden korrigeras igen av exempelvis FloorAdjuster.
- Säkrare höjdmätning som inte stör originalavataren eller andra verktygs AnimationMode-tillstånd.

## [3.0.7] - 2026-08-12
- Åtgärdat förskjuten synvinkel och onormal knäböjning i ryggläge tillsammans med höjdverktyg som FloorAdjuster.
- Åtgärdat fel när PosingSystem ligger utanför avataren (tack PancakeTorto1se).
- Åtgärdat att fortsatt bearbetning efter misslyckad avataruppladdning orsakade fel.
- Åtgärdat felaktig upptäckt av ändrade inställningar direkt efter förberäkning.
- Förbättrad automatisk import av förflyttningsrörelser.
- Varningar för vissa avatarer med särskilda riggar.
- Tillagt ändringsbekräftelse och spegling av justeringsvärden i animationsjusteringsfönstret (tack kraihd).
- Tillagt vägledning vid fel i andra verktyg och kontroller av felkänsliga delar.

## [3.0.6] - 2026-03-17
- Åtgärdat kraftigt förvrängda poser på vissa avatarer med egen ursprunglig posstyrning.

## [3.0.5] - 2026-01-31
- Åtgärdat Unity-krascher med vissa ExpressionMenus.
- Åtgärdat avatarproblem med integrations-Prefab för ごろ寝EX (tack あずき).
- Åtgärdat felaktig rotation vid sammanslagning av justeringsanimationer.

## [3.0.4] - 2026-01-11
- Vissa förbättringar för avatarer i Prefabs.
- Tillagt borttagning av licens.
- Åtgärdat många poser med felaktig nacke.
- Något snabbare öppning av Inspector.
- Ikoner skapas även vid förberäkning, och texten på avatarens uppdateringsknapp ändrad.
- Varningar döljs om förberäkning aldrig körts, eftersom många verkar avstå från den.
- Onödiga resurser borttagna.
- Åtgärdat att fingrar inte kunde justeras.

## [3.0.3] - 2026-01-04
- Åtgärdat att en annan förinställning än den valda tillämpades (tack あずき).

## [3.0.2] - 2026-01-02
- Stöd för Unitys mörka tema.
- Åtgärdat förvrängda poser vid rotation i animationsjustering.
- Ändrad storlek och aktiverad komprimering för genererade menyikoner, samt inställning för ännu mindre ikoner.
- Återinfört spårningsintegration och automatisk import av avatarrörelser, som togs bort i 3.0.0.

## [3.0.1] - 2025-12-29
- Åtgärdat fel i inställning av standardrörelser.
- Åtgärdat att avatarposer förvrängdes av sig själva.

## [3.0.0] - 2025-12-28
- Tillagt förberäkning.
- Tillagt animationsjustering.
- Tillagt förinställningar.

## [2.2.5] - 2025-05-08
- Löst kompatibilitetsproblem med vissa verktyg.

## [2.2.4] - 2025-04-04
- Åtgärdat utebliven poseväxling med vissa avatarer och ModularAvatar-versioner.

## [2.2.3] - 2025-03-13
- Åtgärdat felaktiga rörelser på vissa avatarer, exempelvis hopp med 森羅.
- Åtgärdat ibland felaktigt standardvärde för Gester av.

## [2.2.2] - 2025-03-06
- Åtgärdat fel i vissa miljöer.

## [2.2.1] - 2025-02-05
- Åtgärdat Unity-krascher.
- Version tillagd i verktygsnamnet i NDMF Console.

## [2.2.0] - 2025-02-02
- Tillagt val för att stänga av gester och använda animationens handform.

## [2.1.6] - 2025-02-02
- Åtgärdat förvrängda poser tillsammans med vissa verktyg.
- Åtgärdat inställningsberoende fel.

## [2.1.5] - 2024-12-10
- Löst konflikter med vissa verktyg.
- Tillagt knapp för borttagning av Unitypackage-versionen.

## [2.1.4] - 2024-12-08
- Åtgärdat fel på vissa avatarer.
- Åtgärdat oanvändbart fotlås vid konflikter med verktyg eller avatarer.
- Åtgärdat att avatarens pose återgick till VRC-standard i skrivbordsläge.

## [2.1.3] - 2024-12-01
- Åtgärdat utebliven poseväxling tillsammans med avatarer eller verktyg som använder fel typ för VRMode.
- Tillagt visning i NDMF-Console när olika parametertyper orsakar verktygskonflikter.

## [2.1.2] - 2024-12-01
- Tillagt förklaring i NDMF-Console när andra verktygs fel gör att Unisaki Posing System misslyckas vid avatarbygge.
- Åtgärdat byggfel på vissa avatarer.
- Förbättrat beteende direkt efter avatarinläsning.
- Avatarens ursprungliga förflyttningshantering tas bort eftersom den kan stoppa funktionen på vissa avatarer.

## [2.1.1] - 2024-11-20
- Åtgärdat MergeAnimator-relaterade fel i PosingOverride.

## [2.1.0] - 2024-11-20
- Löst att fötter och höfter hamnade under marken i skrivbordsläge så att alla poser kan visas korrekt.
- Tillagt poseväxling oberoende av huvudhöjd.
- Tillagt läge utan ikongenerering för uppladdning av Quest-avatarer.
- Tillagt flera varningar vid avatarproblem.
- Löst konflikter mellan låsfunktioner och AFK eller andra verktygs armlås.
- Tillagt automatiskt nacklås i ryggläge.

## [2.0.0] - 2024-11-12
- Utgiven version med VPM/VCC-stöd.
- Ändrat verktygets visningsnamn vid fel #1.
- Tillagt användarvillkor #5.
