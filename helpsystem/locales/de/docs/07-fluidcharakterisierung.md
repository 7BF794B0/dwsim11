# Fluidcharakterisierung

Der Assistent Fluidcharakterisierung (*Fluid Characterization*) erzeugt die Pseudokomponenten eines Fluids aus einer Analyse des Fluids: aus den Bulk-Eigenschaften einer Plusfraktion (C7+), aus einer Destillationskurve, aus einer Tabelle von Schnitten oder aus einem gespeicherten Assay. Er teilt außerdem ein Polymer in Schnitte seiner Molmassenverteilung auf, erstellt ein Copolymer für PC-SAFT und charakterisiert mit dem Stoffdatenpaket Asphaltene (PC-SAFT) (*Asphaltenes (PC-SAFT)*) ein Öl aus seiner SARA-Analyse. Der Assistent ist in der klassischen und in der plattformübergreifenden Oberfläche derselbe, und er ersetzt die Fenster früherer Versionen für die C7+-Charakterisierung, für die Charakterisierung über Destillationskurven, für die Tabelle der Pseudokomponenten, für die Verwaltung von Erdöl-Assays, für die Polymercharakterisierung und für die Asphaltencharakterisierung.

Sie können ihn auf eine dieser Arten öffnen:

- über **Extras \> Fluidcharakterisierung** (*Tools \> Fluid Characterization*) einer Simulation, in beiden Oberflächen;

- über die Schaltflächen der Gruppe Erdölfraktionen (*Petroleum Fractions*) in den Komponenteneinstellungen der Simulation, die ihn mit den Bulk-Eigenschaften, mit einem gespeicherten Assay oder mit einer Destillationskurve öffnen;

- über **Erdölfraktionen (C7+)** (*Petroleum Fractions (C7+)*) und **Erdölfraktionen aus Destillationskurven** (*Petroleum Fractions From Distillation Curves*) im Schritt Komponenten (*Compounds*) des Assistenten Neue Simulation (*New Simulation*).

Die Schritte sind auf der linken Seite des Assistenten aufgeführt, und sie hängen vom Ausgangspunkt ab. Sobald Sie einen Schritt gesehen haben, können Sie mit einem Klick auf seinen Namen zu ihm zurückkehren, die Daten ändern und die Pseudokomponenten erneut ansehen. In der Simulation ändert sich nichts, bis Sie im letzten Schritt auf **Fertig stellen** (*Finish*) klicken.

#### Ausgangspunkt



<a id="fig:fluid-start"></a>
![<span id="fig:fluid-start" data-label="fig:fluid-start"></span>Die Ausgangspunkte (<em>Starting Point</em>) des Assistenten Fluidcharakterisierung (<em>Fluid Characterization</em>).](images/screens_fluid/start.png)

*Abbildung 1: <span id="fig:fluid-start" data-label="fig:fluid-start"></span>Die Ausgangspunkte (<em>Starting Point</em>) des Assistenten Fluidcharakterisierung (<em>Fluid Characterization</em>).*



Wählen Sie aus, was Sie über das Fluid wissen:

- **Bulk-Eigenschaften einer Plusfraktion (*Bulk Properties of a Plus Fraction*):** die Molmasse, die relative Dichte oder der mittlere Siedepunkt einer C7+-Fraktion. Der Assistent teilt sie mit Gammaverteilungen dieser Eigenschaften (Whitson) in Pseudokomponenten auf.

- **Destillationskurve (*Distillation Curve*):** eine Kurve nach TBP (ASTM D2892), ASTM D86, D1160, D2887 oder EFV, die der Assistent in eine TBP-Kurve umrechnet und in Pseudokomponenten aufteilt.

- **Tabelle der Pseudokomponenten (*Table of Pseudocomponents*):** eine Zeile pro Pseudokomponente mit dem, was Sie über sie wissen. Die Korrelationen schätzen ab, was die Zeile leer lässt.

- **Gespeichertes Assay (*Saved Assay*):** ein Assay, das eine Charakterisierung in der Simulation gespeichert hat, oder eine Assay-Datei (.dwasf). Die nächsten Schritte zeigen seine Daten, und Sie können sie vor der Charakterisierung ändern.

- **Polymer:** Schnitte eines Polymers entlang seiner Molmassenverteilung oder ein Copolymer aus zwei Wiederholungseinheiten.

- **SARA-Öl für Asphaltene (*SARA Oil for Asphaltenes*):** dieser Ausgangspunkt erscheint, wenn das Paket Asphaltene (PC-SAFT) (*Asphaltenes (PC-SAFT)*) installiert ist, und er wird am Ende dieses Abschnitts beschrieben.

#### Bulk-Eigenschaften



<a id="fig:fluid-bulk"></a>
![<span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Die Bulk-Eigenschaften (<em>Bulk Properties</em>) einer Plusfraktion.](images/screens_fluid/bulk.png)

*Abbildung 2: <span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Die Bulk-Eigenschaften (<em>Bulk Properties</em>) einer Plusfraktion.*



Geben Sie mindestens eine der folgenden Größen der Plusfraktion an: die Molmasse, die relative Dichte oder den mittleren normalen Siedepunkt. Je mehr davon Sie angeben, desto besser wird die Aufteilung; die relative Dichte ist die nützlichste Größe, und die Viskositäten bei zwei Temperaturen verbessern die Viskosität des Öls. Wenn Sie nur den Siedepunkt angeben, bestimmt der Assistent die Molmasse und die relative Dichte jedes Schnitts gemeinsam.

Die Verteilung beginnt bei der Molmasse, der relativen Dichte und dem Siedepunkt der leichtesten Komponente, die die Plusfraktion enthalten kann; die Standardwerte sind 80, 0.7 und 333 K, die zu einer C7+-Fraktion passen. Die PNA-Analyse der Fraktion ist optional; wenn Sie sie angeben, erhält jede Pseudokomponente dieselben Anteile an Paraffinen, Naphthenen und Aromaten.

#### Destillationskurve



<a id="fig:fluid-curve"></a>
![<span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Eine Destillationskurve (<em>Distillation Curve</em>), die in den Assistenten eingefügt wurde.](images/screens_fluid/curve.png)

*Abbildung 3: <span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Eine Destillationskurve (<em>Distillation Curve</em>), die in den Assistenten eingefügt wurde.*



Wählen Sie die Kurve und die Basis des destillierten Anteils (Flüssigvolumen, Stoffmenge oder Masse), und geben Sie die Punkte ein. Sie können die Punkte auch mit **Aus der Zwischenablage einfügen** (*Paste From the Clipboard*) einfügen, zum Beispiel aus einer Tabellenkalkulation, oder sie aus einer XLSX-, CSV- oder Textdatei importieren. Der Assistent liest die Spaltentitel einer Datei (Distilled, T, MW, SG usw., mit der Einheit in Klammern, wie in „T (C)“); wenn eine Datei keine Titel hat, liest er die Spalten in der Reihenfolge der Tabelle.

Die Temperaturspalte ist erforderlich, und die übrigen Spalten sind optional:

- **Molmasse und SG:** wenn die Kurve diese Werte angibt, interpoliert der Assistent sie in der Mitte jedes Schnitts, statt sie abzuschätzen. Die Spalte SG kann die Dichte bei 20 C (d20) enthalten.

- **Viskositäten 1 und 2:** kinematische Viskositäten bei den beiden Temperaturen, die unter der Tabelle angegeben werden.

- **P, N und A:** die PNA-Analyse der Punkte, die in der Mitte jedes Schnitts interpoliert wird.

Mit dem Watson-K (*Watson K*) der Probe wird eine D1160-Kurve von 10 mmHg auf Atmosphärendruck umgerechnet. Die Molmasse und die API-Dichte der Probe sind optional: wenn Sie sie angeben, skaliert der Assistent die Molmassen und die relativen Dichten der Schnitte so, dass die Probe diese Werte hat. Eine EFV-Kurve wird in D86 und dann in TBP umgerechnet, und die Umrechnung benötigt die relative Dichte der Probe; diese stammt aus der API-Dichte, aus der Spalte SG oder, wenn keine von beiden angegeben ist, aus einem Standardwert von 0.85.

#### Leichtsieder und Verunreinigungen



<a id="fig:fluid-lightends"></a>
![<span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Die Leichtsieder (<em>Light Ends</em>) eines Rohöls.](images/screens_fluid/lightends.png)

*Abbildung 4: <span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Die Leichtsieder (<em>Light Ends</em>) eines Rohöls.*



Ein Rohöl-Assay gibt seine Leichtsieder getrennt von der Destillationskurve an: eine kurze Liste realer Komponenten, von den Inertgasen und Methan bis zu den Pentanen, jede mit ihrem Anteil am gesamten Rohöl. Sie machen nur wenige Prozent aus, bestimmen aber den leichten Bereich des Flashs, sodass ein Rohöl, das nur aus der Kurve charakterisiert wurde, nicht das Gas bildet, das das reale Rohöl bildet. Fügen Sie eine Zeile pro Komponente mit ihrem prozentualen Anteil am gesamten Fluid hinzu, und wählen Sie die Basis der Prozentangaben (Stoffmenge, Masse oder Flüssigvolumen). Die definierte Zusammensetzung einer Plusfraktion gehört in dieselbe Liste.

Wenn die Kurve nur das Material umfasst, das nach dem Abtrennen der Leichtsieder übrig blieb, werden die Pseudokomponenten auf den Anteil herunterskaliert, den die Leichtsieder ihnen lassen. Wenn die Kurve am gesamten Rohöl gemessen wurde, aktivieren Sie **Die Kurve umfasst die Leichtsieder** (*The curve covers the light ends*), damit die Schnitte oberhalb der Leichtsieder beginnen und dasselbe Material nicht doppelt gezählt wird; die Leichtsieder müssen dann auf der Basis der Kurve angegeben werden. Der Assistent weist eine Komponente, die oberhalb der Heptane siedet, eine Pseudokomponente oder eine doppelt genannte Komponente zurück, und er warnt Sie vor einer Komponente zwischen den Pentanen und den Heptanen.

Die Verunreinigungen des gesamten Fluids sind optional: Schwefel, Stickstoff und Mercaptanschwefel, Nickel, Vanadium, Eisen und Natrium, der Conradson-Kohlenstoffrückstand, die Asphaltene und die Gesamtsäurezahl. Der Assistent verteilt sie nach dem Siedepunkt auf die Pseudokomponenten, mit mehr Schwefel und Metallen in den schweren Schnitten und mehr Mercaptanen in den leichten. Die Grundoperationen der Raffination lesen sie zusammen mit der PNA-Analyse der Pseudokomponenten. Eine Tabelle der Pseudokomponenten nimmt ebenfalls die Verunreinigungen des gesamten Fluids auf.

#### Schnitte



<a id="fig:fluid-cuts"></a>
![<span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>Die angepasste TBP-Kurve und die Schnitte (<em>Cuts</em>).](images/screens_fluid/cuts.png)

*Abbildung 5: <span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>Die angepasste TBP-Kurve und die Schnitte (<em>Cuts</em>).*



Der Assistent rechnet die Kurve in eine TBP-Kurve um (Riazi für D86, Daubert für D2887, Wauquier und Maxwell-Bonnell für D1160), legt ein Polynom durch sie und teilt sie in eine Anzahl von Schnitten mit gleicher Temperaturspanne oder bei den Temperaturen, die Sie angeben. Jeder Schnitt wird zu einer Pseudokomponente bei seinem mittleren Siedepunkt. Das Diagramm zeigt die umgerechneten Punkte, die angepasste Kurve und die Mitte jedes Schnitts.

#### Korrelationen

Wählen Sie die Korrelationen, die die Eigenschaften der Pseudokomponenten abschätzen: die Molmasse (Winn, Riazi, Lee-Kesler oder Farah), die relative Dichte und die Viskosität der Schnitte, wenn die Kurve sie nicht angibt, die kritische Temperatur und den kritischen Druck (Riazi-Daubert, Riazi 2005, Lee-Kesler, Farah, Twu oder die PNA-gewichtete Methode nach Riazi) und den azentrischen Faktor (Lee-Kesler oder Korsten). Die bereits ausgewählten Korrelationen passen zu den meisten Erdölfraktionen. Die Korrelationen nach Farah bestimmen den kritischen Punkt aus den Viskositäten der Schnitte, sodass sie zu Fraktionen mit gemessenen Viskositäten passen.

Der Assistent kann außerdem den azentrischen Faktor jeder Pseudokomponente so anpassen, dass das Stoffdatenpaket der Simulation ihren Siedepunkt wiedergibt, und den Rackett-Parameter so, dass das Paket ihre relative Dichte wiedergibt. Die Volumentranslation der Gleichungen von Peng-Robinson und Soave-Redlich-Kwong passt er immer an die relative Dichte an.

#### Tabelle der Pseudokomponenten

Geben Sie eine Zeile pro Pseudokomponente ein, fügen Sie sie ein oder importieren Sie sie: ihren Namen, ihren Stoffmengenanteil im Fluid (optional) und mindestens eine der Größen Molmasse, Siedepunkt und relative Dichte. Die kritische Temperatur und der kritische Druck, der azentrische Faktor und die PNA-Analyse sind optional. Die Werte, die eine Zeile angibt, werden beibehalten, und die Korrelationen schätzen die übrigen ab. Wenn die Zeilen keine Stoffmengenanteile angeben, erhält der Strom gleiche Stoffmengenanteile.

#### Polymer



<a id="fig:fluid-polymer"></a>
![<span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Die Schnitte eines Polymers.](images/screens_fluid/polymer.png)

*Abbildung 6: <span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Die Schnitte eines Polymers.*



Um ein Polymer in Schnitte aufzuteilen, wählen Sie das Basispolymer (eine Komponente, deren Formel auf n endet), seine zahlenmittlere Molmasse, seine Polydispersität, die Anzahl der Schnitte und die Verteilung (Schulz-Zimm oder log-normal). Die Schnitte haben dieselbe CAS-Nummer wie das Basispolymer, sodass PC-SAFT dessen Segmentparameter wiederverwendet, und nur die Molmasse und mit ihr die Segmentzahl ändern sich von Schnitt zu Schnitt. Die zahlenmittlere und die gewichtsmittlere Molmasse der Schnitte stimmen mit denen der Verteilung überein.

Um ein Copolymer zu erstellen, wählen Sie die beiden Wiederholungseinheiten, den Massenanteil der zweiten Einheit, die zahlenmittlere Molmasse des Copolymers und die Sequenz (statistisch oder alternierend). Die Simulation benötigt ein PC-SAFT-Stoffdatenpaket, und die Schaltfläche Fertig stellen (*Finish*) überträgt die Zusammensetzung und die Sequenz des Copolymers auf jedes PC-SAFT-Stoffdatenpaket der Simulation.

#### Überprüfung



<a id="fig:fluid-review"></a>
![<span id="fig:fluid-review" data-label="fig:fluid-review"></span>Die Pseudokomponenten einer Destillationskurve im Schritt Überprüfung (<em>Review</em>).](images/screens_fluid/review.png)

*Abbildung 7: <span id="fig:fluid-review" data-label="fig:fluid-review"></span>Die Pseudokomponenten einer Destillationskurve im Schritt Überprüfung (<em>Review</em>).*



Der Schritt Überprüfung zeigt die Pseudokomponenten mit ihren Stoffmengenanteilen, Siedepunkten, relativen Dichten, Molmassen, kritischen Punkten, azentrischen Faktoren und Viskositäten sowie ein Diagramm der Stoffmengenanteile über dem Siedepunkt. Bei einem Assay vergleicht die Qualitätsprüfung unter der Tabelle die Molmasse, die relative Dichte, die API-Dichte, den Siedepunkt und die Viskositäten des Assays mit denen des charakterisierten Fluids, und sie listet die Leichtsieder auf. Um die Pseudokomponenten zu ändern, kehren Sie zu den Daten oder zu den Korrelationen zurück.

#### Ergebnis verwenden



<a id="fig:fluid-use"></a>
![<span id="fig:fluid-use" data-label="fig:fluid-use"></span>Was die Schaltfläche Fertig stellen (<em>Finish</em>) mit den Pseudokomponenten macht.](images/screens_fluid/use.png)

*Abbildung 8: <span id="fig:fluid-use" data-label="fig:fluid-use"></span>Was die Schaltfläche Fertig stellen (<em>Finish</em>) mit den Pseudokomponenten macht.*



Wählen Sie aus, was die Schaltfläche Fertig stellen mit den Pseudokomponenten macht:

- **Die Pseudokomponenten zur Simulation hinzufügen (*Add the pseudocomponents to the simulation*):** die Pseudokomponenten und die Leichtsieder werden zu den Komponenten der Simulation und zu jedem Stoffstrom hinzugefügt.

- **Einen Stoffstrom mit dem Fluid hinzufügen (*Add a material stream with the fluid*):** ein neuer Strom erhält die Zusammensetzung des Fluids bei der Temperatur, dem Druck und dem Massenstrom, die Sie angeben, mit den Verunreinigungen der Pseudokomponenten.

- **Das Assay in der Simulation speichern (*Save the assay in the simulation*):** das Assay behält die Daten, die Leichtsieder und die Verunreinigungen, sodass Sie mit **Gespeichertes Assay** (*Saved Assay*) erneut davon ausgehen können.

- **Das Assay in einer Datei speichern (*Save the assay to a file*):** eine Assay-Datei (.dwasf), die eine andere Simulation öffnen kann.

- **Die Pseudokomponenten zu einer Komponentendatenbank (XML) hinzufügen (*Add the pseudocomponents to a compound database (XML)*):** eine Benutzerdatenbank, die die Komponenteneinstellungen laden können.

Die Pseudokomponenten sind nur in der Simulation verfügbar, zu der sie hinzugefügt wurden, es sei denn, Sie fügen sie einer Komponentendatenbank hinzu.

#### SARA-Öl für Asphaltene



<a id="fig:fluid-sara"></a>
![<span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>Das SARA-Öl (<em>SARA Oil</em>) des Stoffdatenpakets Asphaltene (PC-SAFT) (<em>Asphaltenes (PC-SAFT)</em>).](images/screens_fluid/sara.png)

*Abbildung 9: <span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>Das SARA-Öl (<em>SARA Oil</em>) des Stoffdatenpakets Asphaltene (PC-SAFT) (<em>Asphaltenes (PC-SAFT)</em>).*



Mit dem Stoffdatenpaket Asphaltene (PC-SAFT) (Patreon, Premium+) charakterisiert der Assistent ein Öl aus der Zusammensetzung seines Gases und der SARA-Analyse seines Stock-Tank-Öls, wie im Kapitel des Pakets beschrieben. Die leichten Komponenten stammen aus der Komponentenliste der Simulation, fügen Sie sie also zuerst dort hinzu. Geben Sie die Gaszusammensetzung des Lagerstättenfluids an, oder die des Separatorgases zusammen mit dem Gas/Öl-Verhältnis, außerdem die Gesättigten, Aromaten, Harze und Asphaltene des Stock-Tank-Öls, seine Molmasse und, optional, seine Dichte sowie die Daten des Asphaltens. Der zweite Schritt zeigt die Pseudokomponenten und ihre PC-SAFT-Parameter. Die Schaltfläche Fertig stellen (*Finish*) fügt sie der Simulation hinzu, fügt das Stoffdatenpaket Asphaltene (PC-SAFT) hinzu, wenn die Simulation es nicht enthält, und fügt den Strom des Lagerstättenöls hinzu, wenn Sie seinen Namen angeben. Sie können auch von einer Asphalten-Falldatei (.dwasph) ausgehen.

