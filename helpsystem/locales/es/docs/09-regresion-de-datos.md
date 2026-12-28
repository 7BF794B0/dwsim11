# Regresión de datos

El asistente de regresión de datos ajusta los parámetros de interacción binaria de un paquete de propiedades a datos medidos de equilibrio de fases de un par de compuestos. Ábralo con **Archivo \> Nuevo estudio de regresión de datos** (*File \> New Data Regression Study*) o con la tarjeta **Regresión de datos** (*Data Regression*) de la pantalla de bienvenida en la interfaz clásica, y con **Herramientas \> Regresión de datos** (*Tools \> Data Regression*) en la interfaz multiplataforma. También se abre cuando usted abre un archivo de caso de regresión (.dwrsd), y desde los parámetros de interacción de un paquete de propiedades NRTL o UNIQUAC: con el botón **Regresión** (*Regress*) junto a un par en la interfaz multiplataforma, y con **Regress this binary** en el menú contextual de un par en la interfaz clásica.

El asistente ajusta los parámetros de los siguientes modelos:

- NRTL (A12 y A21 en cal/mol y el parámetro de no aleatoriedad alpha12), UNIQUAC y Wilson (A12 y A21 en cal/mol);

- Peng-Robinson, Soave-Redlich-Kwong y Lee-Kesler-Plöcker (kij);

- Peng-Robinson-Stryjek-Vera 2 en las formas de Margules (PRSV2-M) y de van Laar (PRSV2-VL) (kij y kji).

Acepta los siguientes tipos de datos:

- equilibrio líquido-vapor a presión constante (T-x-y), a temperatura constante (P-x-y), o con T y P medidas en cada punto (T-P-x-y);

- equilibrio líquido-líquido a presión constante (T-x-x), a temperatura constante (P-x-x), o con T y P medidas en cada punto (T-P-x-x);

- equilibrio sólido-líquido de mezclas con un eutéctico y de soluciones sólidas (temperaturas de liquidus y de solidus).

El asistente tiene ocho pasos, que se listan en su lado izquierdo. Una vez que usted ha visto un paso, puede volver a él con un clic en su nombre. Fuera del asistente no cambia nada hasta que usted hace clic en **Finalizar** (*Finish*) en el último paso, de modo que puede ejecutar la regresión, ver los resultados, volver a los datos o al modelo y ejecutarla de nuevo tantas veces como necesite.

#### Punto de partida



<a id="fig:regression-start"></a>
![<span id="fig:regression-start" data-label="fig:regression-start"></span>El punto de partida del asistente de Regresión de datos (<em>Data Regression</em>).](images/screens_regression/step1.png)

*Figura 1: <span id="fig:regression-start" data-label="fig:regression-start"></span>El punto de partida del asistente de Regresión de datos (<em>Data Regression</em>).*



Elija **Nueva regresión** (*New Regression*) para empezar con una tabla vacía, **Abrir un caso guardado** (*Open a Saved Case*) para continuar una regresión que guardó antes, o **Abrir un ejemplo** (*Open an Example*) para cargar uno de los ejemplos que vienen con DWSIM. Los ejemplos cubren datos de ELV, ELL y ESL con modelos de actividad y ecuaciones de estado.

El asistente guarda los casos como archivos de texto en formato JSON con la extensión .dwrsd. También abre los archivos binarios .dwrsd de DWSIM 2 a 10 y los archivos .dwrsd2 de versiones anteriores de DWSIM 11.

#### Compuestos



<a id="fig:regression-compounds"></a>
![<span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Los compuestos de los datos y el tipo de equilibrio.](images/screens_regression/step2.png)

*Figura 2: <span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Los compuestos de los datos y el tipo de equilibrio.*



Escriba un título para la regresión y elija el primer y el segundo compuesto en las dos listas. Puede buscar en una lista por nombre, número CAS o fórmula. Las fracciones molares de los datos (x1 e y1) son las del primer compuesto, y A12 es el parámetro del primer compuesto en el segundo.

Luego elija el tipo de equilibrio (ELV, ELL, ESL o solución sólida) y lo que los datos mantienen constante: la presión, la temperatura, o ninguna de las dos cuando ambas se miden en cada punto.

#### Datos experimentales



<a id="fig:regression-data"></a>
![<span id="fig:regression-data" data-label="fig:regression-data"></span>Los datos experimentales de la regresión.](images/screens_regression/step3.png)

*Figura 3: <span id="fig:regression-data" data-label="fig:regression-data"></span>Los datos experimentales de la regresión.*



Cuando los datos mantienen constante la presión o la temperatura, ingrésela en el campo de la parte superior, en cualquier unidad. La tabla tiene una fila por punto y una columna por valor medido. Elija las unidades de las temperaturas y de las presiones de la tabla en las listas que están sobre ella. Si usted desmarca un punto en la columna **Usar** (*Use*), la regresión lo deja fuera, y el punto permanece en la tabla.

Hay cinco formas de llenar la tabla:

- **Escribir los puntos:** haga clic en **Agregar fila** (*Add Row*) y escriba los valores de cada punto.

- **Pegar desde una hoja de cálculo:** copie un bloque de celdas en una hoja de cálculo, haga clic en la primera celda de la tabla y presione Ctrl+V. El bloque llena la tabla a partir de esa celda, y la tabla recibe filas nuevas cuando el bloque va más allá de la última. **Pegar desde el portapapeles** (*Paste From the Clipboard*) hace lo mismo con toda la tabla.

- **Importar un archivo:** elija un libro XLSX (el asistente lee su primera hoja) o un archivo CSV, TSV o TXT en **Importar los puntos desde un archivo** (*Import the points from a file*). Cuando la primera fila tiene títulos como T, P, x1, y1 (x1 y x2 para LLE, x1, T liquidus (*Liquidus T*) y T solidus (*Solidus T*) para SLE, T, g1 y g2 para coeficientes de actividad a dilución infinita), el asistente ubica cada columna por su título, y lee la unidad de un título como `T (K)` o `P / kPa`. Cuando el archivo no tiene títulos, las columnas siguen el orden de la tabla. Si **Una importación reemplaza los puntos de la tabla** (*An import replaces the points of the table*) está marcada, la importación ocupa el lugar de los puntos que tenía la tabla.

- **Buscar en KDB (*Search the KDB*):** descarga datos de ELV del par desde el Korean Thermophysical Properties Data Bank.

- **Buscar en la base de datos local (*Search the Local Database*):** busca en la base de datos local de equilibrio de fases, que se describe en la sección [Búsqueda de datos binarios de equilibrio de fases](#sub:regression-thermoml).

Cuando un punto de ELV tiene una composición y una temperatura o una presión, **Calcular los valores faltantes** (*Calculate the Missing Values*) calcula los valores vacíos del punto (T, P, x1 o y1) con un modelo y los parámetros de su banco de datos: el punto de burbuja a partir de una composición del líquido, o el punto de rocío a partir de una composición del vapor.

Debajo de la tabla, el asistente verifica los datos mientras usted escribe: señala las fracciones molares fuera del intervalo de 0 a 1, los valores vacíos que los datos necesitan, los puntos que repiten uno anterior y una tabla que tiene menos puntos que parámetros tiene el modelo. El gráfico muestra los puntos.

Para datos T-x-y y P-x-y, el asistente también ejecuta la prueba de áreas de Herington. Calcula los coeficientes de actividad a partir de los datos con un vapor ideal y las presiones de vapor de los compuestos, y compara las áreas de $\ln(\gamma_{1}/\gamma_{2})$ por encima y por debajo de cero en función de $x_{1}$ . D es el área neta sobre el área total, en porcentaje. Los datos isobáricos pasan la prueba cuando $D-J<10$ , donde $J=150\,(T_{max}-T_{min})/T_{min}$ , y los datos isotérmicos pasan cuando $D<10$ . Los datos rara vez cubren x1 de 0 a 1, así que tome la prueba como una guía. Si los datos no pasan la prueba, verifique las composiciones del vapor, o ajuste solamente las temperaturas o las presiones.

La regresión puede ajustar más de una tabla a la vez. **Agregar un Conjunto de Datos** (*Add a Data Set*) agrega una tabla de otro tipo: VLE T-x-y, P-x-y o T-P-x-y, LLE, coeficientes de actividad a dilución infinita o azeótropos. Cada conjunto tiene su propia tabla, su propia temperatura o presión constante y su propio peso, y **Conjunto de datos en la tabla** (*Data set in the table*) elige el conjunto que muestra la tabla. **Quitar Este Conjunto de Datos** (*Remove This Data Set*) elimina el conjunto que está en la tabla. Los datos principales, cuyo tipo se elige en el paso Compuestos (*Compounds*), siempre permanecen.

- **Coeficientes de actividad a dilución infinita** (*Activity coefficients at infinite dilution*): cada punto tiene la temperatura y el coeficiente de actividad a dilución infinita del primer compuesto en el segundo (g1), del segundo en el primero (g2), o ambos. El modelo los calcula a una fracción molar de 1E-8, y para ellos se necesita un modelo de actividad (NRTL, UNIQUAC o Wilson).

- **Azeótropos** (*Azeotropes*): cada punto tiene la temperatura, la presión y la fracción molar del primer compuesto en el azeótropo. El modelo calcula el punto de burbuja de ese líquido a esa presión, y la regresión compara la temperatura de burbuja con la medida y la composición del vapor con la del líquido, ya que ambas son iguales en un azeótropo.

Con más de un conjunto de datos, la función objetivo suma la media de las desviaciones al cuadrado de cada conjunto multiplicada por su peso. Para que se puedan sumar conjuntos de tipos diferentes, las desviaciones de temperaturas y presiones se dividen por los valores medidos, las de fracciones molares se toman tal cual y las de coeficientes de actividad se toman en escala logarítmica, todas en porcentaje. Un peso de 0 deja un conjunto fuera del ajuste, y los resultados siguen mostrando cómo lo predice el modelo.

#### Modelo



<a id="fig:regression-model"></a>
![<span id="fig:regression-model" data-label="fig:regression-model"></span>El modelo y sus parámetros.](images/screens_regression/step4.png)

*Figura 4: <span id="fig:regression-model" data-label="fig:regression-model"></span>El modelo y sus parámetros.*



El asistente recomienda hasta tres modelos para los compuestos y los datos: modelos de actividad (NRTL, UNIQUAC, Wilson) para ELV de compuestos polares a baja presión, para ELL y para ESL, y ecuaciones de estado para hidrocarburos, gases y presiones por encima de 10 bar. Lee-Kesler-Plöcker aparece primero cuando un gas liviano, como el hidrógeno, se combina con un compuesto más pesado. Usted puede elegir cualquier otro modelo de la lista. Como el modelo de Wilson no puede describir dos fases líquidas, el asistente no lo ofrece para datos de ELL.

La tabla de parámetros tiene el valor inicial y los límites de cada parámetro. Marque **Fijo** (*Fixed*) para mantener un parámetro en su valor inicial, por ejemplo alpha12 de NRTL en 0.3. Un buen valor inicial es importante, porque dos conjuntos diferentes de parámetros pueden describir igualmente bien unos pocos puntos. Los botones debajo de la tabla ayudan con esto:

- **Estimar con UNIFAC (*Estimate With UNIFAC*)** y **Estimar con Modified UNIFAC (Dortmund) (*Estimate With Modified UNIFAC (Dortmund)*):** ajustan los parámetros del modelo de actividad a los coeficientes de actividad que UNIFAC predice a partir de la estructura de los compuestos.

- **Usar los valores del banco de datos (*Use the Databank Values*):** toma los parámetros que el banco de datos de DWSIM tiene para el par, cuando los tiene.

- **Restablecer los parámetros (*Reset the Parameters*):** vuelve a los valores y límites predeterminados del modelo.

Si **Vapor ideal** (*Ideal vapor*) está marcada, los coeficientes de fugacidad del vapor son 1 y toda la no idealidad queda en el líquido; si no está marcada, Peng-Robinson calcula el vapor. Use los parámetros en la simulación con la misma elección. Para UNIQUAC y NRTL y datos a más de una temperatura, **Dependencia de A12 y A21 con la temperatura** (*Temperature dependence of A12 and A21*) ajusta A12 y A21 como $A+B\,T$ o $A+B\,T+C\,T^{2}$ , con T en K, a todos los puntos de todos los conjuntos de datos a la vez, y alpha12 permanece constante. Cuando los datos son una sola tabla, el asistente ajusta primero los parámetros a cada temperatura y traza una recta o una parábola a través de ellos, y el ajuste de todos los puntos parte de ahí. Cuando hay varios conjuntos de datos, $A+B\,T+C\,T^{2}$ parte de $A+B\,T$ . El resultado tiene A, B y C de ambos parámetros. Si los parámetros ajustados a coeficientes de actividad a dilución infinita predicen dos líquidos donde los datos no los tienen, puede ayudar dejar libre alpha12.

#### Opciones de la regresión



<a id="fig:regression-options"></a>
![<span id="fig:regression-options" data-label="fig:regression-options"></span>Las opciones de la regresión.](images/screens_regression/step5.png)

*Figura 5: <span id="fig:regression-options" data-label="fig:regression-options"></span>Las opciones de la regresión.*



La regresión minimiza la suma de las desviaciones al cuadrado entre los valores que calcula el modelo y los medidos. Para datos VLE, puede minimizar las desviaciones de la temperatura o presión de burbuja y de la fracción molar del vapor (recomendado), solo de la temperatura o presión, o solo de la composición del vapor. Para datos LLE, minimiza las desviaciones de las composiciones de ambos líquidos, y para datos SLE, las de las temperaturas de liquidus y solidus. Si **Desviaciones relativas** (*Relative deviations*) está marcada, cada desviación se divide por el valor medido, para que los valores pequeños pesen tanto como los grandes. Con más de un conjunto de datos, el asistente no muestra **Desviaciones relativas**, porque en ese caso las desviaciones de temperaturas y presiones siempre son relativas.

Los valores predeterminados sirven para la mayoría de los datos: IPOPT como optimizador, una tolerancia de 1E-5 y 250 iteraciones. Si IPOPT no se mueve de los valores iniciales, el asistente continúa con Limited Memory BFGS a partir de ellos y lo indica en los resultados. La lista de optimizadores también tiene Truncated Newton, Nelder-Mead Simplex Downhill y los métodos estocásticos de la biblioteca SwarmOps.

#### Ejecución



<a id="fig:regression-run"></a>
![<span id="fig:regression-run" data-label="fig:regression-run"></span>La ejecución de la regresión, con la función objetivo en cada evaluación.](images/screens_regression/step6.png)

*Figura 6: <span id="fig:regression-run" data-label="fig:regression-run"></span>La ejecución de la regresión, con la función objetivo en cada evaluación.*



Haga clic en **Ejecutar la regresión** (*Run the Regression*). Mientras se ejecuta, el gráfico sigue la función objetivo en cada evaluación y el mejor valor hasta el momento, y el registro lista los parámetros de cada evaluación. Usted puede hacer clic en **Cancelar** (*Cancel*) en cualquier momento; el asistente conserva los mejores parámetros encontrados hasta entonces. **Calcular con los valores iniciales** (*Calculate With the Initial Values*) calcula los puntos una vez con los valores iniciales, sin el optimizador, para que usted pueda ver qué tan lejos de los datos comienza el modelo.

Si usted cambia los datos, el modelo o las opciones después de una ejecución, el asistente le pide que ejecute la regresión de nuevo antes de continuar.

#### Resultados



<a id="fig:regression-results"></a>
![<span id="fig:regression-results" data-label="fig:regression-results"></span>Los resultados: los parámetros, las desviaciones y el diagrama de fases.](images/screens_regression/step7.png)

*Figura 7: <span id="fig:regression-results" data-label="fig:regression-results"></span>Los resultados: los parámetros, las desviaciones y el diagrama de fases.*



El resumen lista los parámetros y, para cada magnitud medida, la desviación absoluta promedio (AAD), la desviación relativa absoluta promedio (AARD, en porcentaje, con las temperaturas en K) y la mayor desviación con su punto. También advierte cuando un parámetro terminó en uno de sus límites, cuando el optimizador usó todas sus iteraciones, cuando el modelo no pudo calcular algunos puntos y cuando una desviación es grande.

Con más de un conjunto de datos, el resumen enumera las desviaciones de cada conjunto, y **Conjunto de datos** (*Data set*) elige el conjunto que muestran el gráfico y la tabla. Para los coeficientes de actividad a dilución infinita, el gráfico los muestra en función de la temperatura. Para los azeótropos, muestra las temperaturas medidas y las temperaturas de burbuja que calcula el modelo a la composición y la presión de cada azeótropo.

El gráfico muestra el diagrama de fases con los puntos medidos y las curvas del modelo, los valores que calcula el modelo frente a los medidos, o la desviación relativa de cada punto. Para datos T-x-y, P-x-y y de ESL, las curvas del diagrama de fases cubren todo el intervalo de composición. La tabla debajo del gráfico lista los valores medidos y calculados de cada punto.

Para mejorar el ajuste, vuelva a los datos, al modelo o a las opciones con los pasos de la izquierda, y ejecute de nuevo. **Usar estos valores como valores iniciales** (*Use These Values as the Initial Values*) hace que la siguiente ejecución comience desde los parámetros encontrados.

#### Uso de los resultados



<a id="fig:regression-use"></a>
![<span id="fig:regression-use" data-label="fig:regression-use"></span>Lo que hace Finalizar (<em>Finish</em>) con los parámetros.](images/screens_regression/step8.png)

*Figura 8: <span id="fig:regression-use" data-label="fig:regression-use"></span>Lo que hace Finalizar (<em>Finish</em>) con los parámetros.*



Marque lo que hace **Finalizar** (*Finish*) con los parámetros:

- **Escribir los parámetros en un paquete de propiedades del diagrama de flujo (*Write the parameters into a property package of the flowsheet*):** esta opción aparece cuando hay una simulación abierta que tiene un paquete del modelo. El asistente escribe solamente los parámetros del par, y los otros pares conservan sus valores. Resuelva el diagrama de flujo de nuevo para usarlos.

- **Guardar el caso de regresión (*Save the regression case*):** guarda los compuestos, los datos, el modelo, las opciones y el registro en un archivo .dwrsd.

- **Agregar los parámetros a una base de datos de parámetros de interacción (XML) (*Add the parameters to an interaction parameter database (XML)*):** un paquete de propiedades puede cargar los parámetros de este archivo en su editor. Cuando el archivo ya tiene parámetros del mismo par y modelo, los nuevos ocupan su lugar.

- **Exportar la tabla de puntos (CSV) (*Export the table of points (CSV)*):** guarda los valores medidos y calculados de cada punto.

Cuando el editor de un paquete de propiedades abrió el asistente para un par, el asistente comienza con los compuestos de ese par y ese modelo, y Finalizar envía los parámetros de vuelta al editor.

#### Búsqueda de datos binarios de equilibrio de fases {#sub:regression-thermoml}

El botón **Buscar en la base de datos local** (*Search the Local Database*) del paso Datos experimentales (*Experimental Data*) busca conjuntos de datos binarios de equilibrio de fases en una copia sin conexión del archivo NIST ThermoML. La primera búsqueda pide descargar la base de datos (unos 94 MB, 800 MB una vez instalada), que se guarda en `%LOCALAPPDATA%/DWSIM/PhaseEquilibrium`; después de eso, las búsquedas se hacen sin conexión.

La búsqueda encuentra los conjuntos de datos del par, filtrados por el tipo de equilibrio del asistente, y los lista por número de puntos, con el tipo de equilibrio, los intervalos de T y P, el método de medición y la cita (autores, revista, año y DOI). Cuando usted elige un conjunto de datos, sus puntos pasan a la tabla: temperatura, presión y fracciones molares del líquido, y las fracciones molares del vapor en los datos de ELV.

