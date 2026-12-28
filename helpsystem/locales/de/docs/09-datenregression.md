# Datenregression

Der Assistent Datenregression (*Data Regression*) passt die binären Wechselwirkungsparameter eines Stoffdatenpakets an gemessene Phasengleichgewichtsdaten eines Komponentenpaars an. Öffnen Sie ihn in der klassischen Oberfläche mit **Datei \> Neue Datenregressionsstudie** (*File \> New Data Regression Study*) oder mit der Karte **Datenregression** des Startbildschirms und in der plattformübergreifenden Oberfläche mit **Extras \> Datenregression** (*Tools \> Data Regression*). Er öffnet sich auch, wenn Sie eine Regressionsfalldatei (.dwrsd) öffnen, und von den Wechselwirkungsparametern eines NRTL- oder UNIQUAC-Stoffdatenpakets aus: in der plattformübergreifenden Oberfläche mit der Schaltfläche **Regressieren** (*Regress*) neben einem Paar und in der klassischen Oberfläche mit **Regress this binary** im Kontextmenü eines Paars.

Der Assistent passt die Parameter der folgenden Modelle an:

- NRTL (A12 und A21 in cal/mol und der Nicht-Zufälligkeitsparameter alpha12), UNIQUAC und Wilson (A12 und A21 in cal/mol);

- Peng-Robinson, Soave-Redlich-Kwong und Lee-Kesler-Plöcker (kij);

- Peng-Robinson-Stryjek-Vera 2 in der Margules-Form (PRSV2-M) und in der van-Laar-Form (PRSV2-VL) (kij und kji).

Er verarbeitet die folgenden Arten von Daten:

- Dampf-Flüssig-Gleichgewicht bei konstantem Druck (T-x-y), bei konstanter Temperatur (P-x-y) oder mit T und P, die an jedem Punkt gemessen wurden (T-P-x-y);

- Flüssig-Flüssig-Gleichgewicht bei konstantem Druck (T-x-x), bei konstanter Temperatur (P-x-x) oder mit T und P, die an jedem Punkt gemessen wurden (T-P-x-x);

- Fest-Flüssig-Gleichgewicht von Gemischen mit einem Eutektikum und von Mischkristallen (Liquidus- und Solidustemperaturen).

Der Assistent hat acht Schritte, die auf seiner linken Seite aufgeführt sind. Sobald Sie einen Schritt gesehen haben, können Sie mit einem Klick auf seinen Namen zu ihm zurückkehren. Außerhalb des Assistenten ändert sich nichts, bis Sie im letzten Schritt auf **Fertig stellen** (*Finish*) klicken, sodass Sie die Regression ausführen, die Ergebnisse ansehen, zu den Daten oder zum Modell zurückkehren und sie so oft wie nötig erneut ausführen können.

#### Ausgangspunkt



<a id="fig:regression-start"></a>
![<span id="fig:regression-start" data-label="fig:regression-start"></span>Der Ausgangspunkt des Assistenten Datenregression (<em>Data Regression</em>).](images/screens_regression/step1.png)

*Abbildung 1: <span id="fig:regression-start" data-label="fig:regression-start"></span>Der Ausgangspunkt des Assistenten Datenregression (<em>Data Regression</em>).*



Wählen Sie **Neue Regression** (*New Regression*), um mit einer leeren Tabelle zu beginnen, **Gespeicherten Fall öffnen** (*Open a Saved Case*), um eine Regression fortzusetzen, die Sie zuvor gespeichert haben, oder **Beispiel öffnen** (*Open an Example*), um eines der Beispiele zu laden, die mit DWSIM geliefert werden. Die Beispiele umfassen VLE-, LLE- und SLE-Daten mit Aktivitätsmodellen und Zustandsgleichungen.

Der Assistent speichert Fälle als Textdateien im JSON-Format mit der Erweiterung .dwrsd. Er öffnet auch die binären .dwrsd-Dateien von DWSIM 2 bis 10 und die .dwrsd2-Dateien früherer Versionen von DWSIM 11.

#### Komponenten



<a id="fig:regression-compounds"></a>
![<span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Die Komponenten der Daten und die Art des Gleichgewichts.](images/screens_regression/step2.png)

*Abbildung 2: <span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Die Komponenten der Daten und die Art des Gleichgewichts.*



Geben Sie einen Titel für die Regression ein und wählen Sie die erste und die zweite Komponente in den beiden Listen aus. Sie können eine Liste nach Name, CAS-Nummer oder Summenformel durchsuchen. Die Stoffmengenanteile der Daten (x1 und y1) sind die der ersten Komponente, und A12 ist der Parameter der ersten Komponente in der zweiten.

Wählen Sie dann die Art des Gleichgewichts (VLE, LLE, SLE oder Mischkristall) und das, was die Daten konstant halten: den Druck, die Temperatur oder keines von beiden, wenn beide an jedem Punkt gemessen werden.

#### Experimentelle Daten



<a id="fig:regression-data"></a>
![<span id="fig:regression-data" data-label="fig:regression-data"></span>Die experimentellen Daten der Regression.](images/screens_regression/step3.png)

*Abbildung 3: <span id="fig:regression-data" data-label="fig:regression-data"></span>Die experimentellen Daten der Regression.*



Wenn die Daten den Druck oder die Temperatur konstant halten, geben Sie diesen Wert in einer beliebigen Einheit in das Feld oben ein. Die Tabelle hat eine Zeile je Punkt und eine Spalte je Messwert. Wählen Sie die Einheiten der Temperaturen und der Drücke der Tabelle in den Listen darüber aus. Wenn Sie das Häkchen eines Punkts in der Spalte **Verwenden** (*Use*) entfernen, lässt die Regression ihn aus, und der Punkt bleibt in der Tabelle.

Es gibt fünf Möglichkeiten, die Tabelle zu füllen:

- **Punkte eingeben:** Klicken Sie auf **Zeile hinzufügen** (*Add Row*) und geben Sie die Werte jedes Punkts ein.

- **Aus einer Tabellenkalkulation einfügen:** Kopieren Sie einen Zellblock in einer Tabellenkalkulation, klicken Sie auf die erste Zelle der Tabelle und drücken Sie Strg+V. Der Block füllt die Tabelle ab dieser Zelle, und die Tabelle erhält neue Zeilen, wenn der Block über die letzte Zeile hinausgeht. **Aus der Zwischenablage einfügen** (*Paste From the Clipboard*) macht dasselbe mit der ganzen Tabelle.

- **Eine Datei importieren:** Wählen Sie unter **Punkte aus einer Datei importieren** (*Import the points from a file*) eine XLSX-Arbeitsmappe (der Assistent liest ihr erstes Blatt) oder eine CSV-, TSV- oder TXT-Datei aus. Wenn die erste Zeile Überschriften wie T, P, x1, y1 enthält (x1 und x2 für LLE, x1, Liquidus T und Solidus T für SLE, T, g1 und g2 für Aktivitätskoeffizienten bei unendlicher Verdünnung), ordnet der Assistent jede Spalte nach ihrer Überschrift zu, und er liest die Einheit aus einer Überschrift wie `T (K)` oder `P / kPa`. Wenn die Datei keine Überschriften hat, folgen die Spalten der Reihenfolge der Tabelle. Wenn **Ein Import ersetzt die Punkte der Tabelle** (*An import replaces the points of the table*) aktiviert ist, tritt der Import an die Stelle der Punkte, die die Tabelle enthielt.

- **KDB durchsuchen (*Search the KDB*):** lädt VLE-Daten des Paars aus der Korean Thermophysical Properties Data Bank herunter.

- **Lokale Datenbank durchsuchen (*Search the Local Database*):** durchsucht die lokale Datenbank für Phasengleichgewichte, die Abschnitt [Suche nach binären Phasengleichgewichtsdaten](#sub:regression-thermoml) beschreibt.

Wenn ein VLE-Punkt eine Zusammensetzung und eine Temperatur oder einen Druck hat, berechnet **Fehlende Werte berechnen** (*Calculate the Missing Values*) die leeren Werte des Punkts (T, P, x1 oder y1) mit einem Modell und den Parametern aus dessen Datenbank: den Siedepunkt aus einer Flüssigkeitszusammensetzung oder den Taupunkt aus einer Dampfzusammensetzung.

Unter der Tabelle prüft der Assistent die Daten während der Eingabe: Er weist auf Stoffmengenanteile außerhalb von 0 bis 1 hin, auf leere Werte, die die Daten benötigen, auf Punkte, die einen früheren Punkt wiederholen, und auf eine Tabelle mit weniger Punkten, als das Modell Parameter hat. Das Diagramm zeigt die Punkte.

Bei T-x-y- und P-x-y-Daten führt der Assistent außerdem den Flächentest nach Herington durch. Er berechnet die Aktivitätskoeffizienten aus den Daten mit einem idealen Dampf und den Dampfdrücken der Komponenten und vergleicht die Flächen von $\ln(\gamma_{1}/\gamma_{2})$ oberhalb und unterhalb von null als Funktion von $x_{1}$ . D ist die Nettofläche bezogen auf die Gesamtfläche, in Prozent. Isobare Daten bestehen den Test, wenn $D-J<10$ gilt, wobei $J=150\,(T_{max}-T_{min})/T_{min}$ , und isotherme Daten bestehen ihn, wenn $D<10$ gilt. Die Daten decken x1 selten von 0 bis 1 ab, daher sollten Sie den Test als Orientierung betrachten. Wenn die Daten ihn nicht bestehen, prüfen Sie die Dampfzusammensetzungen oder passen Sie nur die Temperaturen oder die Drücke an.

Die Regression kann mehr als eine Tabelle gleichzeitig anpassen. **Datensatz hinzufügen** (*Add a Data Set*) fügt eine Tabelle einer anderen Art hinzu: VLE als T-x-y, P-x-y oder T-P-x-y, LLE, Aktivitätskoeffizienten bei unendlicher Verdünnung oder Azeotrope. Jeder Datensatz hat seine eigene Tabelle, seine eigene konstante Temperatur oder seinen eigenen konstanten Druck und seine eigene Gewichtung, und mit **Datensatz in der Tabelle** (*Data set in the table*) wählen Sie den Datensatz, den die Tabelle zeigt. **Diesen Datensatz entfernen** (*Remove This Data Set*) löscht den Datensatz in der Tabelle. Die Hauptdaten, deren Art im Schritt Komponenten (*Compounds*) gewählt wird, bleiben immer erhalten.

- **Aktivitätskoeffizienten bei unendlicher Verdünnung** (*Activity coefficients at infinite dilution*): Jeder Punkt enthält die Temperatur und den Aktivitätskoeffizienten bei unendlicher Verdünnung der ersten Komponente in der zweiten (g1), der zweiten in der ersten (g2) oder beide. Das Modell berechnet sie bei einem Stoffmengenanteil von 1E-8, und sie benötigen ein Aktivitätsmodell (NRTL, UNIQUAC oder Wilson).

- **Azeotrope** (*Azeotropes*): Jeder Punkt enthält die Temperatur, den Druck und den Stoffmengenanteil der ersten Komponente im Azeotrop. Das Modell berechnet den Siedepunkt dieser Flüssigkeit bei diesem Druck, und die Regression vergleicht die Siedetemperatur mit der gemessenen Temperatur und die Zusammensetzung des Dampfes mit der Zusammensetzung der Flüssigkeit, weil beide an einem Azeotrop gleich sind.

Bei mehr als einem Datensatz addiert die Zielfunktion den Mittelwert der quadrierten Abweichungen jedes Datensatzes mal seiner Gewichtung. Damit sich Datensätze verschiedener Art addieren lassen, werden die Abweichungen von Temperaturen und Drücken durch die Messwerte geteilt, die von Stoffmengenanteilen bleiben, wie sie sind, und die von Aktivitätskoeffizienten werden auf einer logarithmischen Skala genommen, alle in Prozent. Bei einer Gewichtung von 0 bleibt ein Datensatz außerhalb der Anpassung, und die Ergebnisse zeigen trotzdem, wie das Modell ihn vorhersagt.

#### Modell



<a id="fig:regression-model"></a>
![<span id="fig:regression-model" data-label="fig:regression-model"></span>Das Modell und seine Parameter.](images/screens_regression/step4.png)

*Abbildung 4: <span id="fig:regression-model" data-label="fig:regression-model"></span>Das Modell und seine Parameter.*



Der Assistent empfiehlt bis zu drei Modelle für die Komponenten und die Daten: Aktivitätsmodelle (NRTL, UNIQUAC, Wilson) für VLE polarer Komponenten bei niedrigem Druck, für LLE und für SLE, und Zustandsgleichungen für Kohlenwasserstoffe, Gase und Drücke über 10 bar. Lee-Kesler-Plöcker steht an erster Stelle, wenn ein leichtes Gas wie Wasserstoff auf eine schwerere Komponente trifft. Sie können jedes andere Modell der Liste wählen. Das Wilson-Modell kann keine zwei flüssigen Phasen beschreiben, daher bietet der Assistent es für LLE-Daten nicht an.

Die Parametertabelle enthält den Anfangswert und die Grenzen jedes Parameters. Setzen Sie ein Häkchen bei **Fest** (*Fixed*), um einen Parameter auf seinem Anfangswert zu halten, zum Beispiel alpha12 von NRTL auf 0.3. Ein guter Anfangswert ist wichtig, weil zwei verschiedene Parametersätze einige wenige Punkte gleich gut beschreiben können. Die Schaltflächen unter der Tabelle helfen dabei:

- **Mit UNIFAC abschätzen (*Estimate With UNIFAC*)** und **Mit Modified UNIFAC (Dortmund) abschätzen (*Estimate With Modified UNIFAC (Dortmund)*):** passen die Parameter des Aktivitätsmodells an die Aktivitätskoeffizienten an, die UNIFAC aus der Struktur der Komponenten vorhersagt.

- **Werte der Datenbank verwenden (*Use the Databank Values*):** übernimmt die Parameter, die die Datenbank von DWSIM für das Paar hat, sofern sie welche hat.

- **Parameter zurücksetzen (*Reset the Parameters*):** kehrt zu den Standardwerten und Grenzen des Modells zurück.

Wenn **Idealer Dampf** (*Ideal vapor*) aktiviert ist, sind die Fugazitätskoeffizienten des Dampfes gleich 1, und die gesamte Nichtidealität liegt in der Flüssigkeit; wenn die Option deaktiviert ist, berechnet Peng-Robinson den Dampf. Verwenden Sie die Parameter in der Simulation mit derselben Einstellung. Für UNIQUAC und NRTL und Daten bei mehr als einer Temperatur passt **Temperaturabhängigkeit von A12 und A21** (*Temperature dependence of A12 and A21*) A12 und A21 als $A+B\,T$ oder $A+B\,T+C\,T^{2}$ , mit T in K, an alle Punkte aller Datensätze gleichzeitig an, und alpha12 bleibt konstant. Wenn die Daten aus einer einzigen Tabelle bestehen, passt der Assistent zuerst die Parameter bei jeder Temperatur an und legt eine Gerade oder eine Parabel durch sie, und die Anpassung aller Punkte geht davon aus. Wenn es mehrere Datensätze gibt, geht $A+B\,T+C\,T^{2}$ von $A+B\,T$ aus. Das Ergebnis enthält A, B und C beider Parameter. Wenn Parameter, die an Aktivitätskoeffizienten bei unendlicher Verdünnung angepasst wurden, zwei Flüssigkeiten vorhersagen, wo die Daten keine haben, kann ein freies alpha12 helfen.

#### Regressionsoptionen



<a id="fig:regression-options"></a>
![<span id="fig:regression-options" data-label="fig:regression-options"></span>Die Optionen der Regression.](images/screens_regression/step5.png)

*Abbildung 5: <span id="fig:regression-options" data-label="fig:regression-options"></span>Die Optionen der Regression.*



Die Regression minimiert die Summe der quadrierten Abweichungen zwischen den Werten, die das Modell berechnet, und den gemessenen Werten. Bei VLE-Daten kann sie die Abweichungen der Siedetemperatur oder des Siededrucks und des Stoffmengenanteils im Dampf (empfohlen), nur die der Temperatur oder des Drucks oder nur die der Dampfzusammensetzung minimieren. Bei LLE-Daten minimiert sie die Abweichungen der Zusammensetzungen beider Flüssigkeiten und bei SLE-Daten die der Liquidus- und der Solidustemperatur. Wenn **Relative Abweichungen** (*Relative deviations*) aktiviert ist, wird jede Abweichung durch den Messwert geteilt, sodass kleine Werte genauso viel Gewicht haben wie große. Bei mehr als einem Datensatz zeigt der Assistent **Relative Abweichungen** nicht an, weil die Abweichungen von Temperaturen und Drücken dann immer relativ sind.

Die Standardeinstellungen passen für die meisten Daten: IPOPT als Optimierer, eine Toleranz von 1E-5 und 250 Iterationen. Wenn IPOPT sich nicht von den Anfangswerten wegbewegt, fährt der Assistent von dort aus mit Limited Memory BFGS fort und meldet dies in den Ergebnissen. Die Liste der Optimierer enthält außerdem Truncated Newton, Nelder-Mead Simplex Downhill und die stochastischen Verfahren der Bibliothek SwarmOps.

#### Ausführen



<a id="fig:regression-run"></a>
![<span id="fig:regression-run" data-label="fig:regression-run"></span>Die Ausführung der Regression mit der Zielfunktion bei jeder Auswertung.](images/screens_regression/step6.png)

*Abbildung 6: <span id="fig:regression-run" data-label="fig:regression-run"></span>Die Ausführung der Regression mit der Zielfunktion bei jeder Auswertung.*



Klicken Sie auf **Regression ausführen** (*Run the Regression*). Während sie läuft, verfolgt das Diagramm die Zielfunktion bei jeder Auswertung und den bisher besten Wert, und das Protokoll listet die Parameter jeder Auswertung auf. Sie können jederzeit auf **Abbrechen** (*Cancel*) klicken; der Assistent behält die besten Parameter, die er bis dahin gefunden hat. **Mit den Anfangswerten berechnen** (*Calculate With the Initial Values*) berechnet die Punkte einmal mit den Anfangswerten, ohne den Optimierer, damit Sie sehen können, wie weit das Modell zu Beginn von den Daten entfernt ist.

Wenn Sie nach einer Ausführung die Daten, das Modell oder die Optionen ändern, fordert der Assistent Sie auf, die Regression erneut auszuführen, bevor Sie fortfahren.

#### Ergebnisse



<a id="fig:regression-results"></a>
![<span id="fig:regression-results" data-label="fig:regression-results"></span>Die Ergebnisse: die Parameter, die Abweichungen und das Phasendiagramm.](images/screens_regression/step7.png)

*Abbildung 7: <span id="fig:regression-results" data-label="fig:regression-results"></span>Die Ergebnisse: die Parameter, die Abweichungen und das Phasendiagramm.*



Die Zusammenfassung listet die Parameter auf und für jede Messgröße die mittlere absolute Abweichung (AAD), die mittlere absolute relative Abweichung (AARD, in Prozent, mit den Temperaturen in K) und die größte Abweichung mit ihrem Punkt. Sie warnt außerdem, wenn ein Parameter an einer seiner Grenzen geendet hat, wenn der Optimierer alle seine Iterationen verbraucht hat, wenn das Modell einige Punkte nicht berechnen konnte und wenn eine Abweichung groß ist.

Bei mehr als einem Datensatz listet die Zusammenfassung die Abweichungen jedes Datensatzes auf, und mit **Datensatz** (*Data set*) wählen Sie den Datensatz, den das Diagramm und die Tabelle zeigen. Bei Aktivitätskoeffizienten bei unendlicher Verdünnung zeigt das Diagramm diese über der Temperatur. Bei Azeotropen zeigt es die gemessenen Temperaturen und die Siedetemperaturen, die das Modell bei der Zusammensetzung und dem Druck jedes Azeotrops berechnet.

Das Diagramm zeigt das Phasendiagramm mit den Messpunkten und den Kurven des Modells, die Werte, die das Modell berechnet, gegenüber den gemessenen oder die relative Abweichung jedes Punkts. Bei T-x-y-, P-x-y- und SLE-Daten decken die Kurven des Phasendiagramms den gesamten Zusammensetzungsbereich ab. Die Tabelle unter dem Diagramm listet die gemessenen und die berechneten Werte jedes Punkts auf.

Um die Anpassung zu verbessern, kehren Sie mit den Schritten auf der linken Seite zu den Daten, dem Modell oder den Optionen zurück und führen Sie die Regression erneut aus. **Diese Werte als Anfangswerte verwenden** (*Use These Values as the Initial Values*) startet die nächste Ausführung mit den gefundenen Parametern.

#### Ergebnisse verwenden



<a id="fig:regression-use"></a>
![<span id="fig:regression-use" data-label="fig:regression-use"></span>Was Fertig stellen (<em>Finish</em>) mit den Parametern macht.](images/screens_regression/step8.png)

*Abbildung 8: <span id="fig:regression-use" data-label="fig:regression-use"></span>Was Fertig stellen (<em>Finish</em>) mit den Parametern macht.*



Setzen Sie Häkchen bei dem, was **Fertig stellen** mit den Parametern machen soll:

- **Parameter in ein Stoffdatenpaket des Fließbilds schreiben (*Write the parameters into a property package of the flowsheet*):** Diese Option erscheint, wenn eine Simulation geöffnet ist und ein Paket des Modells enthält. Der Assistent schreibt nur die Parameter des Paars, und die anderen Paare behalten ihre Werte. Berechnen Sie das Fließbild erneut, um sie zu verwenden.

- **Regressionsfall speichern (*Save the regression case*):** speichert die Komponenten, die Daten, das Modell, die Optionen und das Protokoll in einer .dwrsd-Datei.

- **Parameter zu einer Datenbank für Wechselwirkungsparameter hinzufügen (XML) (*Add the parameters to an interaction parameter database (XML)*):** Ein Stoffdatenpaket kann die Parameter dieser Datei in seinem Editor laden. Wenn die Datei bereits Parameter desselben Paars und Modells enthält, ersetzen die neuen Parameter diese.

- **Tabelle der Punkte exportieren (CSV) (*Export the table of points (CSV)*):** speichert die gemessenen und die berechneten Werte jedes Punkts.

Wenn der Editor eines Stoffdatenpakets den Assistenten für ein Paar geöffnet hat, beginnt der Assistent mit den Komponenten dieses Paars und mit diesem Modell, und Fertig stellen sendet die Parameter zurück an den Editor.

#### Suche nach binären Phasengleichgewichtsdaten {#sub:regression-thermoml}

Die Schaltfläche **Lokale Datenbank durchsuchen** (*Search the Local Database*) des Schritts Experimentelle Daten (*Experimental Data*) durchsucht binäre Phasengleichgewichtsdatensätze in einer Offline-Kopie des NIST-ThermoML-Archivs. Bei der ersten Suche werden Sie gefragt, ob die Datenbank heruntergeladen werden soll (etwa 94 MB, 800 MB nach der Installation); sie wird in `%LOCALAPPDATA%/DWSIM/PhaseEquilibrium` abgelegt, und danach laufen die Suchen offline.

Die Suche findet die Datensätze des Paars, gefiltert nach der Art des Gleichgewichts des Assistenten, und listet sie nach Anzahl der Punkte auf, mit der Art des Gleichgewichts, den Bereichen von T und P, der Messmethode und der Quellenangabe (Autoren, Zeitschrift, Jahr und DOI). Wenn Sie einen Datensatz auswählen, gelangen seine Punkte in die Tabelle: Temperatur, Druck und Stoffmengenanteile der Flüssigkeit sowie bei VLE-Daten die Stoffmengenanteile des Dampfes.

