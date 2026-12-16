# Aufbau und Konfiguration der dynamischen Simulation

#### Einrichtung des dynamischen Modells

Ein dynamisches Modell kann in DWSIM konfiguriert werden, indem man von einem gelösten Fließbild im stationären Modus ausgeht. Außerdem muss jeder Stoffstrom an der Systemgrenze eine Druck- oder eine Durchflussspezifikation haben. Im dynamischen Modus bestimmt eine Grundoperation „Ventil“, die mit diesen Strömen verbunden ist, die Beziehungen zwischen Druck und Durchfluss für den Rest des Fließbilds, während die übrigen Grundoperationen in jedem Zeitschritt gelöst werden (Abbildung [1](#fig:dyn1)). Der Dynamik-Assistent (*Dynamics Wizard*) prüft diese Anforderungen (Abschnitt [Dynamik-Assistent](#sec:dynamics-wizard)) und richtet das Fließbild für den dynamischen Modus ein.



<a id="fig:dyn1"></a>
![<span id="fig:dyn1" data-label="fig:dyn1"></span>Beispiel für ein gültiges Fließbild für den dynamischen Modus. Beide Ströme an der Systemgrenze sind mit Ventilen verbunden. Der Eintrittsstrom hat eine Durchflussspezifikation, während der Austrittsstrom druckspezifiziert ist.](images/screens60/dyn1.png)

*Abbildung 1: <span id="fig:dyn1" data-label="fig:dyn1"></span>Beispiel für ein gültiges Fließbild für den dynamischen Modus. Beide Ströme an der Systemgrenze sind mit Ventilen verbunden. Der Eintrittsstrom hat eine Durchflussspezifikation, während der Austrittsstrom druckspezifiziert ist.*



#### Dynamik-Assistent {#sec:dynamics-wizard}

Der **Dynamik-Assistent** (*Dynamics Wizard*) bereitet eine konvergierte stationäre Simulation für den dynamischen Modus vor. Er liest die Simulation ein, ermittelt, was das dynamische Modell benötigt, schlägt für jeden Befund eine Änderung vor und wendet die Änderungen an, die Sie markiert lassen. Sie öffnen ihn über Dynamik \> Dynamik-Assistent (*Dynamics \> Dynamics Wizard*) und über die Karte Neue dynamische Simulation (*New Dynamic Simulation*) des Startbildschirms, und die Klassische und die Plattformübergreifende Oberfläche zeigen denselben Assistenten. Lösen Sie die Simulation im stationären Zustand, bevor Sie ihn öffnen, weil der Assistent die vorgeschlagenen Größen und Durchflusskoeffizienten aus dem konvergierten Betriebspunkt übernimmt.

Die Schritte sind die folgenden. Wenn ein Schritt keinen Befund hat, blendet der Assistent ihn aus.

- **Prüfung (*Check*):** Der Assistent fasst die Befunde zusammen und zeigt die Werte an, aus denen er seine Vorschläge berechnet: die Ziel-Verweilzeit eines Behälters, die Auslegungsöffnung eines Ventils, die Integrationsschrittweite und die Dauer des Laufs (Abbildung [2](#fig:dynwiz-check)). Wenn Sie einen Wert ändern, schlagen die nächsten Schritte neue Zahlen vor, und **Erneut analysieren** (*Scan Again*) liest die Simulation erneut ein.

- **Abscheider (*Separators*):** Jeder Behälter und jeder Tank erhält eine Größe, einen Normalfüllstand und die Regelkreise, die seinen Druck und seinen Füllstand halten (Abbildung [3](#fig:dynwiz-separators)). Der Assistent legt den Gasraum eines Behälters für die Souders-Brown-Grenze und den Flüssigkeitsraum für die Ziel-Verweilzeit beim Normalfüllstand aus. Wenn Sie die Ausrichtung, den Durchmesser, die Länge oder den Füllstand ändern, berechnet die Tabelle die Verweilzeit und die Gasbelastung neu. Der Druckregelkreis verstellt das Ventil am Gasaustritt, und der Füllstandsregelkreis verstellt das Ventil am Flüssigkeitsaustritt. Wenn ein Behälter einen dritten Austritt für die schwere Flüssigkeit hat, erhält er außerdem einen Regelkreis, der den Stand der Trennschicht hält.

- **Ventile (*Valves*):** Im dynamischen Modus berechnet ein Ventil seinen Durchfluss aus den Drücken auf seinen beiden Seiten, sodass jedes Ventil einen Druckverlust, einen Durchflusskoeffizienten und eine Kennlinie benötigt (Abbildung [4](#fig:dynwiz-valves)). Wenn der Druckverlust im stationären Zustand zu klein ist, um dem Ventil Autorität über den Durchfluss zu geben, schlägt der Assistent einen Auslegungsdruckverlust vor. Für eine Flüssigkeit ist der Auslegungsdruckverlust der größere Wert von 0.7 bar und 25 % des Eintrittsüberdrucks, und für ein Gas ist er der größere Wert von 0.5 bar und 10 % des Eintrittsdrucks, wobei der Austrittsdruck mindestens bei der Hälfte des Eintrittsdrucks bleibt. Anschließend legt der Assistent den Durchflusskoeffizienten (Kv) so aus, dass das Ventil den stationären Durchfluss bei der Auslegungsöffnung durchlässt, schaltet das Ventil in den Kv-Modus und aktiviert seine Kennlinie: linear an einem Flüssigkeitsaustritt, den ein Füllstandsregelkreis verstellt, und gleichprozentig an den anderen Ventilen. Wenn ein Austritt eines Abscheiders oder eines Tanks direkt zu einem Produkt führt, fügt der Assistent dort ein Ventil ein. Wenn Sie einen Druck, die Öffnung oder den Kv-Wert ändern, berechnet die Tabelle den Rest neu.

- **Ströme (*Streams*):** Im dynamischen Modus hält jeder Strom entweder seinen Druck oder seinen Durchfluss, und das Netzwerk berechnet die jeweils andere Größe. Ein Zulauf hält seinen Durchfluss, und die Einheit, in die er eintritt, berechnet seinen Druck. Ein Produkt hält seinen Druck, und die Einheit, die es verlässt, berechnet seinen Durchfluss. Die Tabelle listet die Zuläufe, die Produkte und die dazwischenliegenden Ströme, die ihren Durchfluss halten, mit der Spezifikation auf, die jeder von ihnen halten soll.

- **Holdup, Hydraulik (*Hydraulics*), Regelung (*Control*) und Integrator:** Diese Schritte listen die übrigen Befunde auf, einen pro Zeile, mit der Einstellung und dem Wert, die der Assistent vorschlägt. Der Schritt Holdup prüft die Volumina von Reaktoren, Erhitzern, Kühlern, Wärmeübertragern, Maschinen und Kolonnenbehältern anhand der Durchflüsse, die sie führen. Der Schritt Hydraulik gibt Erhitzern, Wärmeübertragern, Pumpen und Verdichtern einen Strömungsleitwert. Der Schritt Regelung listet die Probleme der Regelkreise auf, die die Simulation bereits hat, und der Schritt Integrator legt die Integrationsschrittweite, die Dauer und die Variablen fest, die der Lauf aufzeichnet.

- **Zusammenfassung (*Summary*):** Der Assistent listet die Änderungen auf, die er anwenden wird. Wenn **Nach dem Anwenden der Änderungen einen kurzen Test ausführen** (*Run a short test after applying the changes*) markiert ist, führt der Assistent nach dem Anwenden der Änderungen einige Integrationsschritte aus.



<a id="fig:dynwiz-check"></a>
![<span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>Der Schritt Prüfung des Dynamik-Assistenten.](images/screens111/dynwiz_check.png)

*Abbildung 2: <span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>Der Schritt Prüfung des Dynamik-Assistenten.*





<a id="fig:dynwiz-separators"></a>
![<span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>Der Schritt Abscheider des Dynamik-Assistenten.](images/screens111/dynwiz_separators.png)

*Abbildung 3: <span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>Der Schritt Abscheider des Dynamik-Assistenten.*





<a id="fig:dynwiz-valves"></a>
![<span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>Der Schritt Ventile des Dynamik-Assistenten.](images/screens111/dynwiz_valves.png)

*Abbildung 4: <span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>Der Schritt Ventile des Dynamik-Assistenten.*



Wenn Sie auf **Fertig stellen** (*Finish*) klicken, wendet der Assistent die markierten Änderungen in der Reihenfolge der Schritte an, löst die Simulation erneut im stationären Zustand, damit der dynamische Lauf vom neuen Betriebspunkt aus startet, und führt den Test aus. Der Schritt **Ergebnis** (*Result*) listet dann die angewendeten Änderungen, das Ergebnis der stationären Lösung und das Ergebnis des Tests auf (Abbildung [5](#fig:dynwiz-result)). Wenn eine Änderung fehlschlägt oder der Test mit einem Fehler abbricht, weist der Schritt darauf hin.

Bei den Ventilen, die der Assistent auslegt, ist die Option **Dynamischer Modus: vorgegebene Durchflüsse mit der vollständigen Ventilgleichung lösen** (*Dynamic mode: solve flow specs with the full valve equation*) aktiviert, damit der dynamische Lauf dieselben Drücke erreicht wie der stationäre Zustand (Abschnitt [Ventil](34-dynamische-eigenschaften-der-grundoperationen.md#sec:valve-dynamics)).



<a id="fig:dynwiz-result"></a>
![<span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>Der Schritt Ergebnis des Dynamik-Assistenten.](images/screens111/dynwiz_result.png)

*Abbildung 5: <span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>Der Schritt Ergebnis des Dynamik-Assistenten.*



#### Ereignissätze

Dynamische Ereignisse sind Eigenschaftsänderungen, die in einem festgelegten Zeitschritt auftreten. Eine Gruppe dynamischer Ereignisse heißt Ereignissatz (*Event Set*).

Eigenschaftsänderungen können vom vorherigen Zustand „plötzlich“ (Sprungänderung), linear, log-linear, invers log-linear oder zufällig zwischen den beiden Zuständen übergehen (dem Referenzzustand und dem Zustand, den das Ereignis selbst festlegt).

#### Ursache-Wirkungs-Matrizen

Eine Ursache-Wirkungs-Matrix enthält die Verriegelungen der Anlage. Jede Verriegelung der Matrix überwacht eine oder mehrere Ursachen, und wenn diese erfüllt sind, löst die Verriegelung aus und ihre Wirkungen übernehmen die Anlage, bis die Verriegelung von selbst zurückfällt oder, falls sie selbsthaltend ist, bis sie zurückgesetzt wird. Ein Zeitplan führt die Matrix aus, die seine Einstellung Ursache-Wirkungs-Matrix (*Cause-and-Effect Matrix*) nennt, und der Integrator wertet die Verriegelungen nach jedem Schritt aus. Der Simulator für das Bedienertraining (*Operator Training Simulator*) führt dieselbe Matrix als seine Verriegelungen aus, und die Studien zu HAZOP, LOPA und Änderungsmanagement (*Management of Change*) lesen sie als die Schutzeinrichtungen der Anlage.

Eine Verriegelung hat die folgenden Einstellungen:

- **Ursachen** (*Causes*): Eine Ursache vom Typ **Alarm** ist erfüllt, solange der LL-, L-, H- oder HH-Alarm einer Anzeige aktiv ist. Eine Ursache vom Typ **Vergleichen** (*Compare*) vergleicht eine Eigenschaft eines Objekts mit einem Wert in den Einheiten der Ursache (eine leere Einheit bedeutet SI), und eine Anzeige wird über ihren Messwert verglichen. Eine Ursache vom Typ **Verriegelung ausgelöst** (*Item tripped*) ist erfüllt, solange eine andere Verriegelung derselben Matrix ausgelöst ist, sodass sich eine kaskadierte Auslösung ergibt.

- **Logik** (*Logic*): Die Verriegelung löst aus, wenn alle ihre Ursachen erfüllt sind, wenn eine beliebige Ursache erfüllt ist oder, mit **Abstimmung** (*Voting*), wenn mindestens so viele Ursachen erfüllt sind, wie die Verriegelung verlangt (2 bei einer 2oo3-Abstimmung).

- **Verzögerung** (*Delay*): Die Ursachen müssen für diese Anzahl Sekunden simulierter Zeit erfüllt sein, bevor die Verriegelung auslöst.

- **Selbsthaltend** (*Latching*): Wenn die Verriegelung selbsthaltend ist, bleibt sie ausgelöst, bis sie zurückgesetzt wird; andernfalls fällt sie zurück, sobald ihre Ursachen nicht mehr erfüllt sind. Eine neue Verriegelung ist selbsthaltend. Die Verriegelungen von Dateien, die mit älteren Versionen erstellt wurden, sind nicht selbsthaltend, weil die ersten Matrizen mit ihrem Alarm zurückfielen.

- **Not-Halt-Taster** (*Emergency button*): Der Not-Halt der Leitwarte im Fenster DWSIM 3D löst die Verriegelung aus.

- **Wirkungen** (*Effects*): **Ventil schließen** (*Close valve*) und **Ventil öffnen** (*Open valve*) fahren ein Ventil auf 0 % oder 100 % und sperren seine Spindel, damit die Regler und der Bediener es nicht bewegen können, solange die Auslösung andauert. **Pumpe abschalten** (*Stop pump*) hält die Solldrehzahl einer Pumpe auf null, **Regler auf Hand** (*Controller to manual*) schaltet einen PID-Regler mit einem vorgegebenen Ausgang auf Handbetrieb, und **Eigenschaft setzen** (*Set property*) schreibt bei jedem Schritt einen Wert in eine Eigenschaft.

Die Registerkarte Ursache-Wirkungs-Matrizen (*Cause-and-Effect Matrices*) im Dynamik-Manager (*Dynamics Manager*) listet die Matrizen und ihre Verriegelungen auf. In der klassischen Oberfläche öffnet **Verriegelung bearbeiten...** (*Edit item...*) das Fenster, in dem Sie die Ursachen und die Wirkungen einer Verriegelung bearbeiten, und dasselbe bewirkt ein Doppelklick auf ihre Ursachen oder ihre Wirkungen. In der plattformübergreifenden Oberfläche ist der Editor die Spalte rechts auf der Registerkarte. Wenn ein Lauf endet, listet das Protokoll die ausgelösten Verriegelungen mit dem Zeitpunkt der Auslösung und ihrem Erstauslöser (der Ursache, die die Auslösung vervollständigt hat) auf. Die Fluent API erstellt dieselben Verriegelungen mit DefineCauseAndEffectMatrix, und ihre Methoden ImportCauseAndEffect und ExportCauseAndEffect lesen und schreiben die Arbeitsmappen des nächsten Abschnitts.

##### Excel-Arbeitsmappen der Matrizen

**Nach Excel exportieren...** (*Export to Excel...*) schreibt jede Matrix in eine Arbeitsmappe, ein Tabellenblatt pro Matrix, im Aufbau der Ursache-Wirkungs-Matrix einer Anlage: Die Ursachen stehen in Zeilen, die Wirkungen stehen in Spalten, und ein X markiert die Wirkungen jeder Verriegelung. **Aus Excel importieren...** (*Import from Excel...*) liest eine Arbeitsmappe im selben Aufbau. Bevor DWSIM das Fließbild ändert, listet es die gefundenen Matrizen und die Probleme mit dem Tabellenblatt und der Zelle jedes Problems auf, und wenn die Arbeitsmappe Fehler enthält, importiert DWSIM sie nicht. Eine Matrix mit demselben Namen wie eine Matrix des Fließbilds ersetzt deren Verriegelungen. Eine Verriegelung, die ihren Namen behält, behält auch ihre Identität, sodass die LOPA-Studien ihre SIFs weiterhin finden. Ein Tabellenblatt hat den folgenden Aufbau:

- **Name der Matrix:** Zelle B1 enthält den Namen der Matrix. Wenn B1 leer ist, verwendet DWSIM den Namen des Tabellenblatts.

- **Wirkungen** (*Effects*): Jede Wirkung ist eine Spalte, ab Spalte O. Zeile 1 enthält die Art der Wirkung (Close valve, Open valve, Stop pump, Controller to manual oder Set property), Zeile 2 enthält den Tag des Objekts, Zeile 3 enthält die Eigenschaft einer Wirkung vom Typ Set property, Zeile 4 enthält den Wert einer Wirkung vom Typ Set property oder Controller to manual, und Zeile 5 enthält ihre Einheiten.

- **Ursachen** (*Causes*): Zeile 6 enthält die Überschriften, und ab Zeile 7 ist jede Zeile eine Ursache. Die Spalten A bis G enthalten die Verriegelung und ihre Einstellungen: den Namen, aktiviert (Yes oder No), die Logik (All, Any oder eine Abstimmung wie 2oo3), die Verzögerung in Sekunden, selbsthaltend, den Not-Halt-Taster und die Notizen. Die Spalten H bis N enthalten die Ursache: ihre Art (Alarm, Compare oder Item tripped), den Tag des Objekts (oder bei Item tripped den Namen der Verriegelung), die Eigenschaft, den Operator (\>, \>=, \<, \<=, = oder \<\>), den Wert, die Einheiten und den Alarm (LL, L, H oder HH).

- **Mehrere Ursachen:** Wenn die Zelle der Verriegelung in einer Zeile leer ist, fügt die Zeile der darüberstehenden Verriegelung eine Ursache hinzu. Wenn die Art einer Ursache leer ist, liest DWSIM einen Alarm, wenn die Zeile eine Alarmstufe enthält, und einen Vergleich, wenn sie einen Operator oder einen Wert enthält.

- **Markierungen:** Ein X in einer Wirkungsspalte in einer beliebigen Zeile einer Verriegelung macht die Wirkung zu einem Teil der Verriegelung, und dasselbe gilt für jede andere Markierung außer 0, No und -. Wenn eine Spalte nach den Wirkungen in den Zeilen 1 und 2 leer ist, lässt DWSIM sie unverändert, sodass sie Kommentare enthalten kann.

DWSIM liest die Schlüsselwörter der Arbeitsmappe (die Arten der Ursachen und Wirkungen, All, Any, Yes und No) auf Englisch, unabhängig von der Sprache der Oberfläche. Wenn Sie die Zelle für die Selbsthaltung einer Verriegelung leer lassen, ist die importierte Verriegelung selbsthaltend.

#### Integratoren

Integratoren sind die Komponenten, die das Fließbild in einer dynamischen Simulation nacheinander ausführen. Sie können so konfiguriert werden, dass sie über eine festgelegte Dauer in festen Intervallen laufen und dabei die Löser für die Stoff- und Energiebilanzen nach Wunsch des Benutzers auslösen.

##### Überwachte Variablen

Jeder Integrator kann einen Satz überwachter Variablen haben, das heißt einen Satz von Objekteigenschaften, deren Werte nach jedem Integrationsschritt gespeichert werden. Die Werte überwachter Variablen können exportiert werden, um sie später im Tabellenblatt darzustellen.

#### Zeitpläne

Der Zeitplan (*Schedule*) ist ein Satz von Definitionen, die zusammen als *Fallstudie* im Rahmen einer dynamischen Simulation betrachtet werden können. Damit ein Zeitplan laufen kann, müssen die folgenden Elemente definiert sein:

- Zugeordneter Integrator (*Associated Integrator*) (erforderlich)

- Ereignissatz (optional)

- Ursache-Wirkungs-Matrix (optional)

- Anfangszustand des Fließbilds (*Initial Flowsheet State*) (optional)

Ein Zeitplan kann im Fenster **Integratorsteuerung** (*Integrator Controls*) ausgeführt werden. Nach dem Ausführen eines Zeitplans können die Ergebnisse (Werte der überwachten Variablen in jedem Schritt) in ein neues Tabellenblatt kopiert werden.

