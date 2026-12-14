# Komponenten-Editor

Der Komponenten-Editor (*Compound Creator*) erstellt die Komponenten, die in den Datenbanken nicht enthalten sind: ein Molekül aus seiner Struktur oder aus den Eigenschaften, die Sie kennen, eine aus einer Quelle importierte Komponente, eine Kopie einer Datenbankkomponente, die Sie ändern, einen Feststoff, eine Biomasse oder ein Black Oil. Er ist ein Assistent, der in der klassischen und in der plattformübergreifenden Oberfläche gleich ist, und er ersetzt den bisherigen Komponenten-Editor, das Fenster zum Erstellen neuer Feststoffe, die Komponentenersteller für Biomasse und Black Oil sowie die Fenster für den Import von Komponenten früherer Versionen.

Sie können ihn auf eine dieser Arten öffnen:

- über die Karte **Komponenten und Daten** (*Compounds and Data*) des Startbildschirms;

- über **Datei \> Neue Studie des Komponentenerstellers** (*File \> New Compound Creator Study*), **Datei \> Assistent der Komponentenerstellung** (*File \> Compound Creator Wizard*) oder **Extras \> Assistent der Komponentenerstellung** (*Tools \> Compound Creator Wizard*) einer Simulation in der klassischen Oberfläche und über **Extras \> Komponente erstellen** (*Tools \> Create Compound*) einer Simulation in der plattformübergreifenden Oberfläche;

- über die Importschaltflächen für Komponenten in den Simulationseinstellungen, also Thermo und Chemicals (*Thermo and Chemicals*), Online-Quellen und die lokale ThermoData-Datenbank, die ihn direkt mit dieser Quelle öffnen, und über die Einträge von **Aus anderen Quellen hinzufügen** (*Add From Other Sources*) im Schritt Komponenten des Assistenten Neue Simulation (*New Simulation*);

- indem Sie eine Studiendatei (.dwcsd2 oder die binären .dwcsd-Dateien früherer Versionen) oder eine Komponentendatei (.json) mit **Datei \> Öffnen** (*File \> Open*) öffnen.

Die Schritte sind auf der linken Seite des Assistenten aufgeführt, und sie hängen von der Art der Komponente ab. Sobald Sie einen Schritt gesehen haben, können Sie mit einem Klick auf seinen Namen zu ihm zurückkehren. Außerhalb des Assistenten ändert sich erst etwas, wenn Sie im letzten Schritt auf **Fertig stellen** (*Finish*) klicken. Wenn der Assistent über einer Simulation geöffnet wird, kann Fertig stellen die Komponente zu ihr hinzufügen.

#### Ausgangspunkt



<a id="fig:compound-start"></a>
![<span id="fig:compound-start" data-label="fig:compound-start"></span>Der Ausgangspunkt des Komponenten-Editors (<em>Compound Creator</em>).](images/screens_compound/step1.png)

*Abbildung 1: <span id="fig:compound-start" data-label="fig:compound-start"></span>Der Ausgangspunkt des Komponenten-Editors (<em>Compound Creator</em>).*



Wählen Sie, was Sie über die Komponente wissen:

- **Aus der Struktur (*From the Structure*):** geben Sie die SMILES-Zeichenfolge des Moleküls ein oder zählen Sie seine Gruppen. Der Editor schätzt die Konstanten und die Eigenschaften aus den Gruppen.

- **Aus bekannten Eigenschaften (*From Known Properties*):** geben Sie die Molmasse, den Siedepunkt, den kritischen Punkt und alles Weitere ein, was Sie kennen, und der Editor schätzt den Rest.

- **Aus einer Quelle importieren (*Import from a Source*):** durchsuchen Sie die lokale Reinstoffdatenbank, Cheméo oder die Bibliotheken Thermo und Chemicals, oder lesen Sie eine Komponente aus einer JSON-Datei.

- **Eine Datenbankkomponente kopieren (*Copy a Databank Compound*):** beginnen Sie mit einer Komponente der Datenbanken und ändern Sie, was Sie brauchen, zum Beispiel ihren Namen oder eine ihrer Gleichungen.

- **Ein Feststoff (*A Solid*)**, **Eine Biomasse (*A Biomass*)** und **Ein Black Oil (*A Black Oil*):** die Arten von Komponenten, die einen eigenen Schritt haben, der weiter unten beschrieben wird.

- **Eine gespeicherte Studie öffnen (*Open a Saved Study*):** setzen Sie die Arbeit an einer Komponente fort, die Sie als Studie gespeichert haben.

#### Quelle



<a id="fig:compound-source"></a>
![<span id="fig:compound-source" data-label="fig:compound-source"></span>Die Suche in einer Quelle.](images/screens_compound/source.png)

*Abbildung 2: <span id="fig:compound-source" data-label="fig:compound-source"></span>Die Suche in einer Quelle.*



Dieser Schritt erscheint, wenn Sie eine Komponente importieren oder kopieren. Um zu importieren, wählen Sie die Quelle, geben Sie einen Namen, eine CAS-Nummer oder eine Formel ein und klicken Sie auf **Suchen** (*Search*). Wählen Sie dann die Komponente in den Ergebnissen aus und klicken Sie auf **Ausgewählte Komponente importieren** (*Import the Selected Compound*). Um eine JSON-Datei zu lesen, wählen Sie **JSON-Datei** (*JSON file*) als Quelle und wählen Sie die Datei aus. Um eine Datenbankkomponente zu kopieren, wählen Sie sie in der Liste aus, die Sie nach Name, CAS-Nummer oder Formel durchsuchen können.

Die lokale Reinstoffdatenbank (ThermoData) ist ein Offline-Cache der experimentellen Reinstoffdaten des NIST ThermoML Archive. Wenn Sie sie zum ersten Mal verwenden, laden Sie sie mit **Datenbank herunterladen** (*Download the Database*) herunter. Für die gewählte Komponente nimmt der Editor den besten Datensatz jeder Eigenschaft (zuerst eine Anpassung, die die Quelle liefert, dann den Datensatz mit mehr Punkten, dann die neueste Veröffentlichung), passt eine DIPPR-101-Dampfdruckgleichung an die Punkte an, wenn genügend davon vorhanden sind, und übernimmt die SMILES-Zeichenfolge aus PubChem, wenn der Datensatz keine enthält.

Die Werte, die eine Quelle liefert, werden unverändert übernommen, und der Editor schätzt die übrigen in den nächsten Schritten. Wenn eine Quelle ihre Gleichungskoeffizienten in eigenen Einheiten speichert (ChemSep oder KDB, deren Flüssigkeitsdichte in kmol/m3 angegeben ist), werden sie in die Einheiten einer Benutzerkomponente umgerechnet, und der Editor warnt Sie, wenn er die Einheiten einer Quelle nicht bestimmen kann.

#### Identifikation

Geben Sie den Namen der Komponente ein und, falls vorhanden, ihre CAS-Nummer, ihre Formel und einen Kommentar. Die Simulation und die Stoffdatenpakete kennen die Komponente unter ihrem Namen, daher muss sich der Name von denen der Datenbankkomponenten unterscheiden. Wenn die Komponente Gruppen hat, schreibt der Editor die Formel aus ihnen.

#### Struktur



<a id="fig:compound-structure"></a>
![<span id="fig:compound-structure" data-label="fig:compound-structure"></span>Die Gruppen der Struktur des Moleküls.](images/screens_compound/step3.png)

*Abbildung 3: <span id="fig:compound-structure" data-label="fig:compound-structure"></span>Die Gruppen der Struktur des Moleküls.*



Die Gruppen des Moleküls liefern die Schätzungen der Konstanten und die Parameter der UNIFAC-Modelle. Geben Sie die SMILES-Zeichenfolge des Moleküls ein und klicken Sie auf **Gruppen in der SMILES-Zeichenfolge ermitteln** (*Find the Groups in the SMILES*): Der Editor zerlegt das Molekül in die Gruppen von UNIFAC, der beiden modifizierten UNIFAC-Modelle (Dortmund und NIST) und von Joback und meldet, welche davon das ganze Molekül abdecken. **Gruppen aus der DDB abrufen** (*Get the Groups from the DDB*) liest die UNIFAC- und die modifizierten UNIFAC-Gruppen der Komponente anhand ihrer CAS-Nummer über das Internet aus der Dortmund Data Bank.

Die Gruppentabellen zeigen die Anzahl jeder Gruppe, und Sie können sie ändern oder die Gruppen eines Moleküls ohne SMILES-Zeichenfolge eingeben. Wählen Sie die Tabelle in der Liste **Gruppen** (*Groups*) aus, und aktivieren Sie **Nur die Gruppen des Moleküls anzeigen** (*Show only the groups of the molecule*), um die übrigen auszublenden. Die Joback-Tabelle zeigt die Gruppen, die aus der Struktur stammen, und Sie können ihnen Gruppen hinzufügen. Die letzte Tabelle fügt Atome hinzu, die in den Gruppen nicht enthalten sind.

Wenn das Molekül eine SMILES-Zeichenfolge hat, stammen die Joback-Gruppen aus ihr, weil die SMILES-Zeichenfolge Ringkohlenstoffe unterscheidet; andernfalls stammen sie wie in früheren Versionen aus den UNIFAC-Gruppen. Die Joback-Methode deckt Kohlenstoff, Wasserstoff, Sauerstoff, Stickstoff, Schwefel und die Halogene ab. Bei anderen Atomen schätzt der Editor die Konstanten nicht aus den Gruppen, es sei denn, Sie aktivieren **Konstanten auch dann schätzen, wenn die Joback-Methode nicht jedes Atom abdeckt** (*Estimate the constants even when the Joback method doesn’t cover every atom*).

#### Konstanten



<a id="fig:compound-constants"></a>
![<span id="fig:compound-constants" data-label="fig:compound-constants"></span>Die Konstanten der Komponente.](images/screens_compound/step4.png)

*Abbildung 4: <span id="fig:compound-constants" data-label="fig:compound-constants"></span>Die Konstanten der Komponente.*



Die Tabelle listet die Konstanten der Komponente in den Temperatur- und Druckeinheiten auf, die Sie darüber auswählen. Ein aktiviertes Kästchen **Schätzen** (*Estimate*) bedeutet, dass der Editor den Wert schätzt. Wenn Sie einen Wert eingeben, wird das Kästchen deaktiviert, der Wert bleibt erhalten, und die Schätzungen, die von ihm abhängen, verwenden ihn. Die Spalte **Herkunft** (*Origin*) gibt an, ob ein Wert geschätzt, eingegeben oder importiert wurde (mit dem Namen der Quelle).

Die Schätzungen sind die der Joback-Methode für den Siedepunkt, die kritische Temperatur, den kritischen Druck und die kritische Kompressibilität, den Schmelzpunkt, die Schmelzenthalpie sowie die Bildungsenthalpien und die Gibbs-Bildungsenergien. Der azentrische Faktor ergibt sich mit der Lee-Kesler-Korrelation aus dem Siedepunkt und dem kritischen Punkt, und die Chao-Seader-Parameter ergeben sich aus denselben Werten. Die UNIQUAC-Volumen- und Oberflächenparameter sind die Summen derjenigen der UNIFAC-Gruppen. **Alle Werte neu schätzen** (*Estimate Every Value Again*) aktiviert jedes Kästchen und schätzt jeden Wert aus den Gruppen.

#### Temperaturabhängige Eigenschaften



<a id="fig:compound-tdep"></a>
![<span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Eine an Messpunkte angepasste Dampfdruckgleichung.](images/screens_compound/step5.png)

*Abbildung 5: <span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Eine an Messpunkte angepasste Dampfdruckgleichung.*



Wählen Sie eine Eigenschaft in der Liste aus: den Dampfdruck, die Wärmekapazitäten des idealen Gases und der Flüssigkeit, die Dichte, die Viskosität und die Wärmeleitfähigkeit der Flüssigkeit sowie die Dichte und die Wärmekapazität des Feststoffs. Wählen Sie für jede Eigenschaft die Quelle der Werte:

- **Schätzen (*Estimate*):** der Rechenkern schätzt die Eigenschaft (Lee-Kesler für den Dampfdruck, Rackett für die Flüssigkeitsdichte, Rowlinson-Bondi für die Wärmekapazität der Flüssigkeit), und der Editor schätzt die Wärmekapazität des idealen Gases aus den Joback-Gruppen und die Feststoffdichte aus der Flüssigkeitsdichte am Schmelzpunkt.

- **Koeffizienten eingeben (*Type the coefficients*):** wählen Sie eine der Gleichungen von DWSIM aus oder schreiben Sie einen Ausdruck in T, und geben Sie die Koeffizienten A bis E ein. Die Gleichung liefert die Eigenschaft in den Einheiten einer Benutzerkomponente (Pa, J/(kmol.K), kg/m3 für die Flüssigkeitsdichte, kmol/m3 für die Feststoffdichte, Pa.s, W/(m.K)).

- **An Punkte anpassen (*Fit to points*):** geben Sie die Messpunkte ein oder fügen Sie sie ein, oder importieren Sie sie aus einer Tabellenkalkulation oder einer Textdatei, und klicken Sie auf **Gleichung anpassen** (*Fit the Equation*). Der Editor passt die Gleichung von DWSIM an, die zur Eigenschaft passt (101 für den Dampfdruck und die Flüssigkeitsviskosität, 105 für die Flüssigkeitsdichte und ein Polynom für die übrigen), und zeigt die mittlere Abweichung von den Punkten.

Das Diagramm zeigt den Verlauf der Eigenschaft und, bei einer Anpassung, die Messpunkte.

#### Feststoff, Biomasse und Black Oil



<a id="fig:compound-blackoil"></a>
![<span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Die Daten eines Black Oil.](images/screens_compound/blackoil.png)

*Abbildung 6: <span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Die Daten eines Black Oil.*



Diese drei Arten von Komponenten haben anstelle der Struktur, der Konstanten und der temperaturabhängigen Eigenschaften einen eigenen Schritt:

- **Feststoff (*Solid*):** die Molmasse, die Dichte, die Wärmekapazität sowie die Bildungsenthalpie und die Gibbs-Bildungsenergie. Die Komponente hat einen Schmelzpunkt, einen Siedepunkt und einen kritischen Punkt weit oberhalb jeder Prozesstemperatur, sodass sie in einem Prozess weder schmilzt noch verdampft.

- **Biomasse (*Biomass*):** die Elementarformel (C, H, O, N und S), die Art der Biomasse, die C-mol pro mol und die kinetischen Standardwerte, von denen die Bioreaktoren ausgehen. Der Schritt zeigt die Molmasse, den Reduktionsgrad und die Bildungsenthalpie, die sich aus der Formel ergeben.

- **Black Oil:** den API-Grad des Öls, die relative Dichte des Gases, das Gas-Öl-Verhältnis, den Wasseranteil, zwei optionale Punkte der Ölviskosität und die PVT-Labordaten, mit denen die Korrelationen des Stoffdatenpakets Black Oil kalibriert werden. **Mit den Labordaten kalibrieren** (*Calibrate With the Lab Data*) passt die Multiplikatoren von Rs, Bo, dem Blasenpunkt und der Ölviskosität an.

#### Überprüfung



<a id="fig:compound-review"></a>
![<span id="fig:compound-review" data-label="fig:compound-review"></span>Die Überprüfung der Komponente.](images/screens_compound/step6.png)

*Abbildung 7: <span id="fig:compound-review" data-label="fig:compound-review"></span>Die Überprüfung der Komponente.*



Die Überprüfung zeigt die wichtigsten Werte der Komponente und die Herkunft jeder temperaturabhängigen Eigenschaft, und sie listet die Prüfungen der Komponente auf: eine Molmasse, die nicht zur Formel passt, ein kritischer Punkt, der von einer anderen Komponente kopiert zu sein scheint, eine fehlende Wärmekapazität, eine Anpassung, die nicht gelungen ist, und so weiter. Die Prüfungen hindern Sie nicht daran, fortzufahren. Um die Komponente mit einer Datenbankkomponente zu vergleichen, wählen Sie eine in der Liste aus: Das Diagramm zeigt die Kurven beider Komponenten für die Eigenschaft, die der vorherige Schritt anzeigt.

#### Komponente verwenden



<a id="fig:compound-use"></a>
![<span id="fig:compound-use" data-label="fig:compound-use"></span>Was die Schaltfläche Fertig stellen (<em>Finish</em>) mit der Komponente macht.](images/screens_compound/step7.png)

*Abbildung 8: <span id="fig:compound-use" data-label="fig:compound-use"></span>Was die Schaltfläche Fertig stellen (<em>Finish</em>) mit der Komponente macht.*



Wählen Sie, was die Schaltfläche Fertig stellen mit der Komponente macht:

- **Komponente zur Simulation hinzufügen (*Add the compound to the simulation*):** die Komponente wird den Komponenten der Simulation, über der der Assistent geöffnet wurde, und jedem Stoffstrom hinzugefügt. Wenn die Simulation eine Komponente mit diesem Namen hat, werden deren Werte ersetzt, und die Ströme behalten sie.

- **Komponente als JSON-Datei speichern (*Save the compound as a JSON file*):** jede Simulation kann die Datei in den Komponenteneinstellungen laden.

- **Komponente zu einer Benutzerdatenbank (XML) hinzufügen (*Add the compound to a user database (XML)*):** eine Komponente gleichen Namens in der Datei wird ersetzt.

- **Komponente für die nächsten Sitzungen behalten (*Keep the compound for the next sessions*):** DWSIM lädt die Komponente bei jedem Start zusammen mit den Datenbanken aus dem Ordner addcomps.

- **Studie speichern (*Save the study*):** die Studie speichert die Gruppen, die Punkte und die Einstellungen des Editors, damit Sie sie erneut öffnen und die Komponente ändern können.

Eine Biomasse und ein Black Oil werden standardmäßig für die nächsten Sitzungen behalten. In früheren Versionen musste DWSIM neu gestartet werden, bevor es sie verwenden konnte; jetzt fügt die Schaltfläche Fertig stellen sie auch der geöffneten Simulation hinzu.

