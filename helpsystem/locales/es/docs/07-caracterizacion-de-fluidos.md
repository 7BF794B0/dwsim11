# Caracterización de fluidos

El asistente Caracterización de fluidos (*Fluid Characterization*) crea los pseudocomponentes de un fluido a partir de un análisis del mismo: las propiedades globales de una fracción plus (C7+), una curva de destilación, una tabla de cortes o un ensayo guardado. También divide un polímero en cortes de su distribución de masas molares, construye un copolímero para PC-SAFT y, con el paquete Asfaltenos (PC-SAFT) (*Asphaltenes (PC-SAFT)*), caracteriza un petróleo a partir de su análisis SARA. Es un asistente, igual en la interfaz Clásica y en la Multiplataforma, y sustituye las ventanas de caracterización C7+, de caracterización por curva de destilación, de tabla de pseudocomponentes, del administrador de ensayos de petróleo, de caracterización de polímeros y de caracterización de asfaltenos de las versiones anteriores.

Ábralo de una de estas formas:

- con **Herramientas \> Caracterización de fluidos** (*Tools \> Fluid Characterization*) en una simulación, en ambas interfaces;

- con los botones del grupo Fracciones de petróleo (*Petroleum Fractions*) en la configuración de compuestos de la simulación, que lo abren en las propiedades globales, en un ensayo guardado o en una curva de destilación;

- con **Fracciones de petróleo (C7+)** (*Petroleum Fractions (C7+)*) y **Fracciones de petróleo a partir de curvas de destilación** (*Petroleum Fractions From Distillation Curves*) en el paso Compuestos (*Compounds*) del asistente Nueva simulación (*New Simulation*).

Los pasos se enumeran en el lado izquierdo del asistente y dependen del punto de partida. Una vez que ha visto un paso, puede volver a él con un clic en su nombre, cambiar los datos y ver de nuevo los pseudocomponentes. La simulación no cambia hasta que usted haga clic en **Finalizar** (*Finish*) en el último paso.

#### Punto de partida



<a id="fig:fluid-start"></a>
![<span id="fig:fluid-start" data-label="fig:fluid-start"></span>Los puntos de partida del asistente Caracterización de fluidos (<em>Fluid Characterization</em>).](images/screens_fluid/start.png)

*Figura 1: <span id="fig:fluid-start" data-label="fig:fluid-start"></span>Los puntos de partida del asistente Caracterización de fluidos (<em>Fluid Characterization</em>).*



Elija lo que sabe del fluido:

- **Propiedades globales de una fracción plus (*Bulk Properties of a Plus Fraction*):** la masa molar, la gravedad específica o el punto de ebullición medio de una fracción C7+. El asistente la divide en pseudocomponentes con distribuciones gamma de estas propiedades (Whitson).

- **Curva de destilación (*Distillation Curve*):** una curva TBP (ASTM D2892), ASTM D86, D1160, D2887 o EFV, que el asistente convierte en una curva TBP y divide en pseudocomponentes.

- **Tabla de pseudocomponentes (*Table of Pseudocomponents*):** una fila por pseudocomponente con lo que se sabe de él. Las correlaciones estiman lo que la fila deja vacío.

- **Ensayo guardado (*Saved Assay*):** un ensayo que una caracterización guardó en la simulación, o un archivo de ensayo (.dwasf). Los pasos siguientes muestran sus datos, y usted puede cambiarlos antes de la caracterización.

- **Polímero (*Polymer*):** cortes de un polímero a lo largo de su distribución de masas molares, o un copolímero de dos unidades repetitivas.

- **Petróleo SARA para asfaltenos (*SARA Oil for Asphaltenes*):** este punto de partida aparece cuando el paquete Asfaltenos (PC-SAFT) (*Asphaltenes (PC-SAFT)*) está instalado, y se describe al final de esta sección.

#### Propiedades globales



<a id="fig:fluid-bulk"></a>
![<span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Las propiedades globales de una fracción plus.](images/screens_fluid/bulk.png)

*Figura 2: <span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Las propiedades globales de una fracción plus.*



Indique al menos uno de estos valores de la fracción plus: la masa molar, la gravedad específica o el punto de ebullición normal medio. Cuantos más valores indique, mejor será la división; la gravedad específica es el más útil, y las viscosidades a dos temperaturas mejoran la viscosidad del petróleo. Cuando indica solo el punto de ebullición, el asistente resuelve juntas la masa molar y la gravedad específica de cada corte.

La distribución comienza en la masa molar, la gravedad específica y el punto de ebullición del compuesto más ligero que puede contener la fracción plus, que por defecto son 80, 0.7 y 333 K, valores adecuados para una fracción C7+. El análisis PNA de la fracción es opcional; cuando se indica, todos los pseudocomponentes reciben las mismas fracciones de parafinas, naftenos y aromáticos.

#### Curva de destilación



<a id="fig:fluid-curve"></a>
![<span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Una curva de destilación pegada en el asistente.](images/screens_fluid/curve.png)

*Figura 3: <span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Una curva de destilación pegada en el asistente.*



Elija la curva y la base de la fracción destilada (volumen de líquido, moles o masa) y escriba los puntos. También puede pegarlos con **Pegar desde el portapapeles** (*Paste From the Clipboard*), por ejemplo desde una hoja de cálculo, o importarlos de un archivo XLSX, CSV o de texto. El asistente lee los títulos de las columnas de un archivo (Distilled, T, MW, SG, etc., con la unidad entre paréntesis, como en "T (C)"); cuando un archivo no tiene títulos, lee las columnas en el orden de la tabla.

La columna de temperatura es obligatoria, y las demás columnas son opcionales:

- **Masa molar y SG:** cuando la curva las indica, el asistente las interpola en el punto medio de cada corte en lugar de estimarlas. La columna SG puede contener la densidad a 20 C (d20).

- **Viscosidades 1 y 2:** viscosidades cinemáticas a las dos temperaturas que se indican debajo de la tabla.

- **P, N y A:** el análisis PNA de los puntos, interpolado en el punto medio de cada corte.

El K de Watson (*Watson K*) de la muestra se usa para llevar una curva D1160 de 10 mmHg a la presión atmosférica. La masa molar y la gravedad API de la muestra son opcionales: cuando se indican, el asistente escala las masas molares y las gravedades específicas de los cortes para que la muestra tenga estos valores. Una curva EFV se convierte en D86 y luego en TBP, y la conversión necesita la gravedad específica de la muestra, que se obtiene de la gravedad API, de la columna SG o, cuando no se indica ninguna de ellas, de un valor por defecto de 0.85.

#### Fracciones ligeras y contaminantes



<a id="fig:fluid-lightends"></a>
![<span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Las fracciones ligeras de un crudo.](images/screens_fluid/lightends.png)

*Figura 4: <span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Las fracciones ligeras de un crudo.*



Un ensayo de crudo informa sus fracciones ligeras aparte de la curva de destilación: una lista corta de compuestos reales, desde los inertes y el metano hasta los pentanos, cada uno con una fracción del crudo completo. Son solo un pequeño porcentaje, pero definen la parte inicial del flash, por lo que, si un crudo se caracteriza solo a partir de la curva, no produce el gas que produce el crudo real. Agregue una fila por compuesto, con su porcentaje del fluido completo, y elija la base de los porcentajes (molar, másica o volumen de líquido). La composición definida de una fracción plus va en la misma lista.

Cuando la curva cubre solo el material que quedó después de retirar las fracciones ligeras, los pseudocomponentes se reducen a la parte que las fracciones ligeras les dejan. Cuando la curva se obtuvo con el crudo completo, marque **La curva incluye las fracciones ligeras** (*The curve covers the light ends*) para que los cortes comiencen por encima de ellas y el mismo material no se cuente dos veces; en ese caso, las fracciones ligeras deben estar en la base de la curva. El asistente rechaza un compuesto que hierve por encima de los heptanos, un pseudocomponente o un compuesto indicado dos veces, y le advierte cuando hay un compuesto entre los pentanos y los heptanos.

Los contaminantes del fluido completo son opcionales: azufre, nitrógeno y azufre mercaptano, níquel, vanadio, hierro y sodio, el residuo de carbono Conradson, los asfaltenos y el número de acidez total. El asistente los distribuye entre los pseudocomponentes según el punto de ebullición, con más azufre y metales en los cortes pesados y más mercaptanos en los ligeros. Las operaciones unitarias de refinación los leen, junto con el análisis PNA de los pseudocomponentes. Una tabla de pseudocomponentes también admite los contaminantes del fluido completo.

#### Cortes



<a id="fig:fluid-cuts"></a>
![<span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>La curva TBP ajustada y los cortes.](images/screens_fluid/cuts.png)

*Figura 5: <span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>La curva TBP ajustada y los cortes.*



El asistente convierte la curva en una curva TBP (Riazi para D86, Daubert para D2887, Wauquier y Maxwell-Bonnell para D1160), ajusta un polinomio a ella y la divide en un número de cortes de igual intervalo de temperatura o en las temperaturas que usted indique. Cada corte se convierte en un pseudocomponente en su punto de ebullición medio. El gráfico muestra los puntos convertidos, la curva ajustada y el punto medio de cada corte.

#### Correlaciones

Elija las correlaciones que estiman las propiedades de los pseudocomponentes: la masa molar (Winn, Riazi, Lee-Kesler o Farah), la gravedad específica y la viscosidad de los cortes cuando la curva no las indica, la temperatura y la presión críticas (Riazi-Daubert, Riazi 2005, Lee-Kesler, Farah, Twu o el método de Riazi ponderado por PNA) y el factor acéntrico (Lee-Kesler o Korsten). Las que ya están seleccionadas son adecuadas para la mayoría de las fracciones de petróleo. Las correlaciones de Farah obtienen el punto crítico a partir de las viscosidades de los cortes, por lo que son adecuadas para fracciones con viscosidades medidas.

El asistente también puede ajustar el factor acéntrico de cada pseudocomponente para que el paquete de propiedades de la simulación reproduzca su punto de ebullición, y el parámetro de Rackett para que el paquete reproduzca su gravedad específica. Siempre ajusta la traslación de volumen de las ecuaciones de Peng-Robinson y Soave-Redlich-Kwong a la gravedad específica.

#### Tabla de pseudocomponentes

Escriba, pegue o importe una fila por pseudocomponente: su nombre, su fracción molar en el fluido (opcional) y al menos uno de estos valores: la masa molar, el punto de ebullición o la gravedad específica. La temperatura y la presión críticas, el factor acéntrico y el análisis PNA son opcionales. Los valores que indica una fila se conservan, y las correlaciones estiman los demás. Cuando las filas no indican fracciones molares, la corriente recibe fracciones molares iguales.

#### Polímero



<a id="fig:fluid-polymer"></a>
![<span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Los cortes de un polímero.](images/screens_fluid/polymer.png)

*Figura 6: <span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Los cortes de un polímero.*



Para dividir un polímero en cortes, elija el polímero base (un compuesto cuya fórmula termina en n), su masa molar promedio en número, su polidispersidad, el número de cortes y la distribución (Schulz-Zimm o log-normal). Los cortes comparten el número CAS del polímero base, de modo que PC-SAFT reutiliza sus parámetros de segmento, y de un corte a otro solo cambian la masa molar y, con ella, el número de segmentos. Las masas molares promedio en número y promedio en peso de los cortes coinciden con las de la distribución.

Para construir un copolímero, elija las dos unidades repetitivas, la fracción másica de la segunda, la masa molar promedio en número del copolímero y la secuencia (aleatoria o alternada). La simulación necesita un paquete de propiedades PC-SAFT, y Finalizar (*Finish*) asigna a cada paquete PC-SAFT de la simulación la composición y la secuencia del copolímero.

#### Revisión



<a id="fig:fluid-review"></a>
![<span id="fig:fluid-review" data-label="fig:fluid-review"></span>Los pseudocomponentes de una curva de destilación.](images/screens_fluid/review.png)

*Figura 7: <span id="fig:fluid-review" data-label="fig:fluid-review"></span>Los pseudocomponentes de una curva de destilación.*



La revisión muestra los pseudocomponentes con sus fracciones molares, puntos de ebullición, gravedades específicas, masas molares, puntos críticos, factores acéntricos y viscosidades, y un gráfico de las fracciones molares frente al punto de ebullición. Para un ensayo, la verificación de calidad debajo de la tabla compara la masa molar, la gravedad específica, la gravedad API, el punto de ebullición y las viscosidades del ensayo con los del fluido caracterizado, y enumera las fracciones ligeras. Para cambiar los pseudocomponentes, vuelva a los datos o a las correlaciones.

#### Usar el resultado



<a id="fig:fluid-use"></a>
![<span id="fig:fluid-use" data-label="fig:fluid-use"></span>Lo que hace Finalizar (<em>Finish</em>) con los pseudocomponentes.](images/screens_fluid/use.png)

*Figura 8: <span id="fig:fluid-use" data-label="fig:fluid-use"></span>Lo que hace Finalizar (<em>Finish</em>) con los pseudocomponentes.*



Elija lo que hace Finalizar con los pseudocomponentes:

- **Agregar los pseudocomponentes a la simulación (*Add the pseudocomponents to the simulation*):** los pseudocomponentes y las fracciones ligeras pasan a los compuestos de la simulación y a todas las corrientes de materia.

- **Agregar una corriente de materia con el fluido (*Add a material stream with the fluid*):** una nueva corriente lleva la composición del fluido, a la temperatura, la presión y el flujo másico que usted indique, con los contaminantes de los pseudocomponentes.

- **Guardar el ensayo en la simulación (*Save the assay in the simulation*):** el ensayo conserva los datos, las fracciones ligeras y los contaminantes, de modo que usted puede volver a partir de él con **Ensayo guardado** (*Saved Assay*).

- **Guardar el ensayo en un archivo (*Save the assay to a file*):** un archivo de ensayo (.dwasf) que otra simulación puede abrir.

- **Agregar los pseudocomponentes a una base de datos de compuestos (XML) (*Add the pseudocomponents to a compound database (XML)*):** una base de datos de usuario que la configuración de compuestos puede cargar.

Los pseudocomponentes solo están disponibles en la simulación a la que se agregaron, a menos que usted los agregue a una base de datos de compuestos.

#### Petróleo SARA para asfaltenos



<a id="fig:fluid-sara"></a>
![<span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>El petróleo SARA del paquete Asfaltenos (PC-SAFT) (<em>Asphaltenes (PC-SAFT)</em>).](images/screens_fluid/sara.png)

*Figura 9: <span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>El petróleo SARA del paquete Asfaltenos (PC-SAFT) (<em>Asphaltenes (PC-SAFT)</em>).*



Con el paquete Asfaltenos (PC-SAFT) (Patreon, Premium+), el asistente caracteriza un petróleo a partir de la composición de su gas y del análisis SARA de su petróleo en condiciones de tanque, como se describe en el capítulo del paquete. Los compuestos ligeros se toman de la lista de compuestos de la simulación, así que agréguelos allí primero. Indique la composición del gas del fluido vivo, o la del gas del separador con la relación gas/petróleo, los saturados, aromáticos, resinas y asfaltenos del petróleo en condiciones de tanque, su masa molar y, opcionalmente, su densidad, y los datos del asfalteno. El segundo paso muestra los pseudocomponentes y sus parámetros PC-SAFT. Finalizar (*Finish*) los agrega a la simulación, agrega el paquete Asfaltenos (PC-SAFT) cuando la simulación no lo tiene y agrega la corriente de petróleo vivo cuando usted indica su nombre. También puede partir de un archivo de caso de asfaltenos (.dwasph).

