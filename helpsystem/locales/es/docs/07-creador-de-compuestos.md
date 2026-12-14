# Creador de compuestos

El Creador de compuestos (*Compound Creator*) crea los compuestos que los bancos de datos no tienen: una molécula a partir de su estructura o de las propiedades que usted conoce, un compuesto importado de una fuente, una copia de un compuesto del banco de datos que usted modifica, un sólido, una biomasa o un black oil. Es un asistente, igual en la interfaz clásica y en la interfaz multiplataforma, y reemplaza al Creador de compuestos, a la ventana de creación de sólidos, a los creadores de compuestos de biomasa y de black oil y a las ventanas de importación de compuestos de versiones anteriores.

Ábralo de una de estas formas:

- con la tarjeta **Compuestos y datos** (*Compounds and Data*) de la pantalla de bienvenida;

- con **Archivo \> Nuevo estudio del Creador de compuestos** (*File \> New Compound Creator Study*), **Archivo \> Asistente del Creador de compuestos** (*File \> Compound Creator Wizard*) o **Herramientas \> Asistente del Creador de compuestos** (*Tools \> Compound Creator Wizard*) de una simulación en la interfaz clásica, y con **Herramientas \> Crear componente** (*Tools \> Create Compound*) de una simulación en la interfaz multiplataforma;

- con los botones de importación de compuestos de la configuración de la simulación (Thermo y Chemicals, fuentes en línea, base de datos local ThermoData), que lo abren en esa fuente, y con los elementos de **Agregar desde otras fuentes** (*Add From Other Sources*) en el paso Compuestos del asistente Nueva simulación (*New Simulation*);

- abriendo un archivo de estudio (.dwcsd2, o los archivos binarios .dwcsd de versiones anteriores) o un archivo de compuesto (.json) con **Archivo \> Abrir** (*File \> Open*).

Los pasos se listan en el lado izquierdo del asistente y dependen del tipo de compuesto. Una vez que haya visto un paso, puede volver a él con un clic en su nombre. El asistente no cambia nada fuera de él hasta que usted haga clic en **Finalizar** (*Finish*) en el último paso. Cuando el asistente se abre sobre una simulación, Finalizar puede agregarle el compuesto.

#### Punto de partida



<a id="fig:compound-start"></a>
![<span id="fig:compound-start" data-label="fig:compound-start"></span>El punto de partida del Creador de compuestos (<em>Compound Creator</em>).](images/screens_compound/step1.png)

*Figura 1: <span id="fig:compound-start" data-label="fig:compound-start"></span>El punto de partida del Creador de compuestos (<em>Compound Creator</em>).*



Elija lo que sabe del compuesto:

- **A partir de la estructura (*From the Structure*):** escriba el SMILES de la molécula o cuente sus grupos. El creador estima las constantes y las propiedades a partir de los grupos.

- **A partir de propiedades conocidas (*From Known Properties*):** escriba el peso molecular, el punto de ebullición, el punto crítico y todo lo demás que conozca, y el creador estima el resto.

- **Importar de una fuente (*Import from a Source*):** busque en la base de datos local de compuestos puros, en Cheméo o en las bibliotecas Thermo y Chemicals (*Thermo and Chemicals*), o lea un compuesto de un archivo JSON.

- **Copiar un compuesto del banco de datos (*Copy a Databank Compound*):** parta de un compuesto de los bancos de datos y cambie lo que necesite, por ejemplo su nombre o una de sus ecuaciones.

- **Un sólido** (*A Solid*), **Una biomasa** (*A Biomass*) y **Un black oil (*A Black Oil*):** los tipos de compuesto que tienen un paso propio, descrito más adelante.

- **Abrir un estudio guardado (*Open a Saved Study*):** continúe un compuesto que guardó como estudio.

#### Fuente



<a id="fig:compound-source"></a>
![<span id="fig:compound-source" data-label="fig:compound-source"></span>La búsqueda en una fuente.](images/screens_compound/source.png)

*Figura 2: <span id="fig:compound-source" data-label="fig:compound-source"></span>La búsqueda en una fuente.*



Este paso aparece cuando usted importa un compuesto o copia uno. Para importar, elija la fuente, escriba un nombre, un número CAS o una fórmula y haga clic en **Buscar** (*Search*). Luego elija el compuesto en los resultados y haga clic en **Importar el compuesto seleccionado** (*Import the Selected Compound*). Para leer un archivo JSON, elija **Archivo JSON** (*JSON file*) como fuente y seleccione el archivo. Para copiar un compuesto del banco de datos, elíjalo en la lista, en la que puede buscar por nombre, número CAS o fórmula.

La base de datos local de compuestos puros (ThermoData) es una copia sin conexión de los datos experimentales de compuestos puros del NIST ThermoML Archive. La primera vez que la use, descárguela con **Descargar la base de datos** (*Download the Database*). Para el compuesto que usted elija, el creador toma el mejor registro de cada propiedad (un ajuste que da la fuente, luego el registro con más puntos, luego la publicación más reciente), ajusta una ecuación de presión de vapor DIPPR-101 a los puntos cuando hay suficientes, y toma el SMILES de PubChem cuando el registro no lo tiene.

Los valores que da una fuente se conservan tal como están, y el creador estima los demás en los pasos siguientes. Si una fuente guarda los coeficientes de sus ecuaciones en sus propias unidades (ChemSep o KDB, cuya densidad del líquido está en kmol/m3), estos se convierten a las unidades de un compuesto de usuario, y el creador le avisa cuando no puede determinar las unidades de una fuente.

#### Identificación

Escriba el nombre del compuesto y, si los tiene, su número CAS, su fórmula y un comentario. La simulación y los paquetes de propiedades identifican el compuesto por su nombre, por lo que el nombre debe ser distinto de los de los compuestos del banco de datos. Cuando el compuesto tiene grupos, el creador escribe la fórmula a partir de ellos.

#### Estructura



<a id="fig:compound-structure"></a>
![<span id="fig:compound-structure" data-label="fig:compound-structure"></span>Los grupos de la estructura de la molécula.](images/screens_compound/step3.png)

*Figura 3: <span id="fig:compound-structure" data-label="fig:compound-structure"></span>Los grupos de la estructura de la molécula.*



Los grupos de la molécula dan las estimaciones de las constantes y los parámetros de los modelos UNIFAC. Escriba el SMILES de la molécula y haga clic en **Buscar los grupos en el SMILES** (*Find the Groups in the SMILES*): el creador divide la molécula en los grupos de UNIFAC, de los dos modelos UNIFAC Modificado (Dortmund y NIST) y de Joback, e informa cuáles de ellos cubren toda la molécula. **Obtener los grupos de la DDB** (*Get the Groups from the DDB*) lee por internet los grupos UNIFAC y UNIFAC Modificado del compuesto en la Dortmund Data Bank a partir de su número CAS.

Las tablas de grupos muestran la cantidad de cada grupo, y usted puede cambiarlas o escribir los grupos de una molécula que no tiene SMILES. Elija la tabla en la lista **Grupos** (*Groups*) y marque **Mostrar solo los grupos de la molécula** (*Show only the groups of the molecule*) para ocultar los demás. La tabla de Joback muestra los grupos que provienen de la estructura, y usted puede agregarles grupos. La última tabla agrega los átomos que los grupos no tienen.

Cuando la molécula tiene un SMILES, los grupos de Joback provienen de él, porque el SMILES distingue los carbonos de anillo; si no lo tiene, provienen de los grupos UNIFAC, como en versiones anteriores. El método de Joback cubre el carbono, el hidrógeno, el oxígeno, el nitrógeno, el azufre y los halógenos. Si hay otros átomos, el creador no estima las constantes a partir de los grupos, a menos que usted marque **Estimar las constantes aunque el método de Joback no cubra todos los átomos** (*Estimate the constants even when the Joback method doesn’t cover every atom*).

#### Constantes



<a id="fig:compound-constants"></a>
![<span id="fig:compound-constants" data-label="fig:compound-constants"></span>Las constantes del compuesto.](images/screens_compound/step4.png)

*Figura 4: <span id="fig:compound-constants" data-label="fig:compound-constants"></span>Las constantes del compuesto.*



La tabla lista las constantes del compuesto, en las unidades de temperatura y presión que usted elige encima de ella. Si la casilla **Estimar** (*Estimate*) está marcada, el creador estima el valor. Cuando usted escribe un valor, la casilla se desmarca, el valor se conserva y las estimaciones que dependen de él lo usan. La columna **Origen** (*Origin*) indica si un valor fue estimado, escrito o importado (con el nombre de la fuente).

Las estimaciones son las del método de Joback para el punto de ebullición, la temperatura, la presión y el factor de compresibilidad críticos, el punto de fusión, la entalpía de fusión y las entalpías y energías de Gibbs de formación. El factor acéntrico se obtiene del punto de ebullición y del punto crítico con la correlación de Lee-Kesler, y los parámetros de Chao-Seader se obtienen de los mismos valores. Los parámetros de volumen y de área de UNIQUAC son las sumas de los de los grupos UNIFAC. **Volver a estimar todos los valores** (*Estimate Every Value Again*) marca todas las casillas y estima todos los valores a partir de los grupos.

#### Propiedades dependientes de la temperatura



<a id="fig:compound-tdep"></a>
![<span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Una ecuación de presión de vapor ajustada a puntos medidos.](images/screens_compound/step5.png)

*Figura 5: <span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Una ecuación de presión de vapor ajustada a puntos medidos.*



Elija una propiedad en la lista: la presión de vapor, las capacidades caloríficas de gas ideal y de líquido, la densidad, la viscosidad y la conductividad térmica del líquido, y la densidad y la capacidad calorífica del sólido. Para cada una, elija la fuente de los valores:

- **Estimar (*Estimate*):** el motor estima la propiedad (Lee-Kesler para la presión de vapor, Rackett para la densidad del líquido, Rowlinson-Bondi para la capacidad calorífica del líquido), y el creador estima la capacidad calorífica de gas ideal a partir de los grupos de Joback y la densidad del sólido a partir de la densidad del líquido en el punto de fusión.

- **Escribir los coeficientes (*Type the coefficients*):** elija una de las ecuaciones de DWSIM, o escriba una expresión de T, y escriba los coeficientes A a E. La ecuación devuelve la propiedad en las unidades de un compuesto de usuario (Pa, J/(kmol.K), kg/m3 para la densidad del líquido, kmol/m3 para la densidad del sólido, Pa.s, W/(m.K)).

- **Ajustar a puntos (*Fit to points*):** escriba o pegue los puntos medidos, o impórtelos de una hoja de cálculo o de un archivo de texto, y haga clic en **Ajustar la ecuación** (*Fit the Equation*). El creador ajusta la ecuación de DWSIM que corresponde a la propiedad (101 para la presión de vapor y la viscosidad del líquido, 105 para la densidad del líquido y un polinomio para las demás) y muestra la desviación media respecto de los puntos.

El gráfico muestra la curva de la propiedad y, en un ajuste, los puntos medidos.

#### Sólido, biomasa y black oil



<a id="fig:compound-blackoil"></a>
![<span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Los datos de un black oil.](images/screens_compound/blackoil.png)

*Figura 6: <span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Los datos de un black oil.*



Estos tres tipos de compuesto tienen un paso propio en lugar de los pasos de estructura, constantes y propiedades dependientes de la temperatura:

- **Sólido (*Solid*):** el peso molecular, la densidad, la capacidad calorífica y la entalpía y la energía de Gibbs de formación. El compuesto tiene un punto de fusión, un punto de ebullición y un punto crítico muy por encima de cualquier temperatura de proceso, por lo que no se funde ni se vaporiza en un proceso.

- **Biomasa (*Biomass*):** la fórmula elemental (C, H, O, N y S), el tipo de biomasa, los C-moles por mol y los valores cinéticos predeterminados de los que parten los biorreactores. El paso muestra el peso molecular, el grado de reducción y la entalpía de formación que resultan de la fórmula.

- **Black Oil:** la gravedad API del petróleo, la gravedad específica del gas, la relación gas-petróleo, el corte de agua, dos puntos opcionales de la viscosidad del petróleo y los puntos PVT de laboratorio que calibran las correlaciones del paquete de propiedades Black Oil. **Calibrar con los datos de laboratorio** (*Calibrate With the Lab Data*) ajusta los multiplicadores de Rs, Bo, el punto de burbuja y la viscosidad del petróleo.

#### Revisión



<a id="fig:compound-review"></a>
![<span id="fig:compound-review" data-label="fig:compound-review"></span>La revisión del compuesto.](images/screens_compound/step6.png)

*Figura 7: <span id="fig:compound-review" data-label="fig:compound-review"></span>La revisión del compuesto.*



La revisión muestra los valores principales del compuesto y de dónde proviene cada propiedad dependiente de la temperatura, y lista las verificaciones del compuesto: un peso molecular que no coincide con la fórmula, un punto crítico que parece copiado de otro compuesto, una capacidad calorífica que falta, un ajuste que no tuvo éxito, etc. Las verificaciones no le impiden continuar. Para comparar el compuesto con un compuesto del banco de datos, elija uno en la lista: el gráfico muestra las curvas de ambos para la propiedad que muestra el paso anterior.

#### Usar el compuesto



<a id="fig:compound-use"></a>
![<span id="fig:compound-use" data-label="fig:compound-use"></span>Lo que hace Finalizar (<em>Finish</em>) con el compuesto.](images/screens_compound/step7.png)

*Figura 8: <span id="fig:compound-use" data-label="fig:compound-use"></span>Lo que hace Finalizar (<em>Finish</em>) con el compuesto.*



Elija lo que hace Finalizar con el compuesto:

- **Agregar el compuesto a la simulación (*Add the compound to the simulation*):** el compuesto pasa a los compuestos de la simulación sobre la que se abrió el asistente y a todas las corrientes de materia. Si la simulación tiene un compuesto con ese nombre, sus valores se reemplazan y las corrientes lo conservan.

- **Guardar el compuesto como archivo JSON (*Save the compound as a JSON file*):** cualquier simulación puede cargar el archivo en la configuración de compuestos.

- **Agregar el compuesto a una base de datos del usuario (XML) (*Add the compound to a user database (XML)*):** si el archivo tiene un compuesto con el mismo nombre, este se reemplaza.

- **Conservar el compuesto para las próximas sesiones (*Keep the compound for the next sessions*):** DWSIM carga el compuesto junto con los bancos de datos desde la carpeta addcomps cada vez que se inicia.

- **Guardar el estudio (*Save the study*):** el estudio conserva los grupos, los puntos y las elecciones del creador, para que usted pueda abrirlo de nuevo y cambiar el compuesto.

Una biomasa y un black oil se conservan para las próximas sesiones de forma predeterminada. En versiones anteriores, DWSIM tenía que reiniciarse antes de poder usarlos; ahora Finalizar también los agrega a la simulación abierta.

