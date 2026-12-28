# Regressão de dados

O assistente de Regressão de Dados (*Data Regression*) ajusta os parâmetros de interação binária de um pacote de propriedades a dados medidos de equilíbrio de fases de um par de componentes. Abra-o com **Arquivo \> Novo Estudo de Regressão de Dados** (*File \> New Data Regression Study*) ou com o cartão **Regressão de Dados** da tela de boas-vindas na interface clássica, e com **Ferramentas \> Regressão de Dados** (*Tools \> Data Regression*) na interface multiplataforma. Ele também abre quando você abre um arquivo de caso de regressão (.dwrsd), e a partir dos parâmetros de interação de um pacote de propriedades NRTL ou UNIQUAC: com o botão **Regredir** (*Regress*) ao lado de um par na interface multiplataforma, e com **Regress this binary** no menu de contexto de um par na interface clássica.

O assistente ajusta os parâmetros dos seguintes modelos:

- NRTL (A12 e A21 em cal/mol e o parâmetro de não aleatoriedade alpha12), UNIQUAC e Wilson (A12 e A21 em cal/mol);

- Peng-Robinson, Soave-Redlich-Kwong e Lee-Kesler-Plöcker (kij);

- Peng-Robinson-Stryjek-Vera 2 nas formas de Margules (PRSV2-M) e de van Laar (PRSV2-VL) (kij e kji).

Ele aceita os seguintes tipos de dados:

- equilíbrio líquido-vapor a pressão constante (T-x-y), a temperatura constante (P-x-y), ou com T e P medidas em cada ponto (T-P-x-y);

- equilíbrio líquido-líquido a pressão constante (T-x-x), a temperatura constante (P-x-x), ou com T e P medidas em cada ponto (T-P-x-x);

- equilíbrio sólido-líquido de misturas com eutético e de soluções sólidas (temperaturas liquidus e solidus).

O assistente tem oito etapas, listadas no seu lado esquerdo. Depois que você vê uma etapa, pode voltar a ela com um clique no seu nome. Nada fora do assistente muda até que você clique em **Concluir** (*Finish*) na última etapa, de modo que você pode executar a regressão, examinar os resultados, voltar aos dados ou ao modelo e executá-la de novo quantas vezes precisar.

#### Ponto de partida



<a id="fig:regression-start"></a>
![<span id="fig:regression-start" data-label="fig:regression-start"></span>O ponto de partida do assistente de Regressão de Dados (<em>Data Regression</em>).](images/screens_regression/step1.png)

*Figura 1: <span id="fig:regression-start" data-label="fig:regression-start"></span>O ponto de partida do assistente de Regressão de Dados (<em>Data Regression</em>).*



Escolha **Nova Regressão** (*New Regression*) para começar com uma tabela vazia, **Abrir um Caso Salvo** (*Open a Saved Case*) para continuar uma regressão que você salvou antes, ou **Abrir um Exemplo** (*Open an Example*) para carregar um dos exemplos que acompanham o DWSIM. Os exemplos abrangem dados de VLE, LLE e SLE com modelos de atividade e equações de estado.

O assistente salva os casos como arquivos de texto no formato JSON com a extensão .dwrsd. Ele também abre os arquivos binários .dwrsd do DWSIM 2 ao 10 e os arquivos .dwrsd2 de versões anteriores do DWSIM 11.

#### Componentes



<a id="fig:regression-compounds"></a>
![<span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Os componentes dos dados e o tipo de equilíbrio.](images/screens_regression/step2.png)

*Figura 2: <span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Os componentes dos dados e o tipo de equilíbrio.*



Digite um título para a regressão e escolha o primeiro e o segundo componente nas duas listas. Busque em uma lista pelo nome, pelo número CAS ou pela fórmula. As frações molares dos dados (x1 e y1) são as do primeiro componente, e A12 é o parâmetro do primeiro componente no segundo.

Em seguida, escolha o tipo de equilíbrio (VLE, LLE, SLE ou solução sólida) e o que os dados mantêm constante: a pressão, a temperatura, ou nenhuma delas quando ambas são medidas em cada ponto.

#### Dados experimentais



<a id="fig:regression-data"></a>
![<span id="fig:regression-data" data-label="fig:regression-data"></span>Os dados experimentais da regressão.](images/screens_regression/step3.png)

*Figura 3: <span id="fig:regression-data" data-label="fig:regression-data"></span>Os dados experimentais da regressão.*



Quando os dados mantêm a pressão ou a temperatura constante, informe-a no campo do topo, em qualquer unidade. A tabela tem uma linha por ponto e uma coluna por valor medido. Escolha as unidades das temperaturas e das pressões da tabela nas listas acima dela. Se você desmarcar um ponto na coluna **Usar** (*Use*), a regressão o deixa de fora, e o ponto permanece na tabela.

Há cinco maneiras de preencher a tabela:

- **Digitar os pontos:** clique em **Adicionar Linha** (*Add Row*) e digite os valores de cada ponto.

- **Colar de uma planilha:** copie um bloco de células em uma planilha, clique na primeira célula da tabela e pressione Ctrl+V. O bloco preenche a tabela a partir dessa célula, e a tabela ganha novas linhas quando o bloco ultrapassa a última. **Colar da Área de Transferência** (*Paste From the Clipboard*) faz o mesmo com a tabela inteira.

- **Importar um arquivo:** escolha uma pasta de trabalho XLSX (o assistente lê a primeira planilha) ou um arquivo CSV, TSV ou TXT em **Importar os pontos de um arquivo** (*Import the points from a file*). Quando a primeira linha tem títulos como T, P, x1, y1 (x1 e x2 para LLE, x1, T liquidus (*Liquidus T*) e T solidus (*Solidus T*) para SLE, T, g1 e g2 para coeficientes de atividade em diluição infinita), o assistente posiciona cada coluna pelo título e lê a unidade de um título como `T (K)` ou `P / kPa`. Quando o arquivo não tem títulos, as colunas seguem a ordem da tabela. Com **Uma importação substitui os pontos da tabela** (*An import replaces the points of the table*) marcada, a importação toma o lugar dos pontos que a tabela tinha.

- **Buscar no KDB** (*Search the KDB*): baixa dados de VLE do par do Korean Thermophysical Properties Data Bank.

- **Buscar no Banco de Dados Local** (*Search the Local Database*): busca no banco de dados local de equilíbrio de fases, que a seção [Busca de dados de equilíbrio de fases binários](#sub:regression-thermoml) descreve.

Quando um ponto de VLE tem uma composição e uma temperatura ou uma pressão, **Calcular os Valores Ausentes** (*Calculate the Missing Values*) calcula os valores vazios do ponto (T, P, x1 ou y1) com um modelo e os parâmetros do seu banco de dados: o ponto de bolha a partir de uma composição do líquido, ou o ponto de orvalho a partir de uma composição do vapor.

Abaixo da tabela, o assistente verifica os dados enquanto você digita: ele aponta frações molares fora do intervalo de 0 a 1, valores vazios de que os dados precisam, pontos que repetem um ponto anterior e uma tabela com menos pontos do que o modelo tem parâmetros. O gráfico mostra os pontos.

Para dados T-x-y e P-x-y, o assistente também executa o teste de áreas de Herington. Ele calcula os coeficientes de atividade a partir dos dados com vapor ideal e as pressões de vapor dos componentes, e compara as áreas de $\ln(\gamma_{1}/\gamma_{2})$ acima e abaixo de zero em função de $x_{1}$ . D é a área líquida sobre a área total, em porcentagem. Os dados isobáricos passam no teste quando $D-J<10$ , onde $J=150\,(T_{max}-T_{min})/T_{min}$ , e os dados isotérmicos passam quando $D<10$ . Os dados raramente cobrem x1 de 0 a 1, então tome o teste como uma orientação. Se os dados forem reprovados, verifique as composições do vapor, ou ajuste apenas as temperaturas ou as pressões.

A regressão pode ajustar mais de uma tabela ao mesmo tempo. **Adicionar um Conjunto de Dados** (*Add a Data Set*) adiciona uma tabela de outro tipo: VLE T-x-y, P-x-y ou T-P-x-y, LLE, coeficientes de atividade em diluição infinita ou azeótropos. Cada conjunto tem a sua própria tabela, a sua própria temperatura ou pressão constante e o seu próprio peso, e **Conjunto de dados na tabela** (*Data set in the table*) escolhe o conjunto que a tabela mostra. **Remover Este Conjunto de Dados** (*Remove This Data Set*) exclui o conjunto que está na tabela. Os dados principais, cujo tipo é escolhido na etapa Componentes (*Compounds*), sempre permanecem.

- **Coeficientes de atividade em diluição infinita:** cada ponto tem a temperatura e o coeficiente de atividade em diluição infinita do primeiro componente no segundo (g1), do segundo no primeiro (g2) ou ambos. O modelo os calcula com uma fração molar de 1E-8, e eles precisam de um modelo de atividade (NRTL, UNIQUAC ou Wilson).

- **Azeótropos:** cada ponto tem a temperatura, a pressão e a fração molar do primeiro componente no azeótropo. O modelo calcula o ponto de bolha desse líquido nessa pressão, e a regressão compara a temperatura de bolha com a medida e a composição do vapor com a do líquido, já que as duas são iguais em um azeótropo.

Com mais de um conjunto de dados, a função objetivo soma a média dos desvios ao quadrado de cada conjunto multiplicada pelo seu peso. Para que conjuntos de tipos diferentes possam ser somados, os desvios de temperaturas e pressões são divididos pelos valores medidos, os de frações molares são tomados como estão e os de coeficientes de atividade são tomados em escala logarítmica, todos em porcentagem. Um peso 0 deixa o conjunto fora do ajuste, e os resultados ainda mostram como o modelo o prevê.

#### Modelo



<a id="fig:regression-model"></a>
![<span id="fig:regression-model" data-label="fig:regression-model"></span>O modelo e os seus parâmetros.](images/screens_regression/step4.png)

*Figura 4: <span id="fig:regression-model" data-label="fig:regression-model"></span>O modelo e os seus parâmetros.*



O assistente recomenda até três modelos para os componentes e os dados: modelos de atividade (NRTL, UNIQUAC, Wilson) para VLE de componentes polares a baixa pressão, para LLE e para SLE, e equações de estado para hidrocarbonetos, gases e pressões acima de 10 bar. Lee-Kesler-Plöcker vem primeiro quando um gás leve como o hidrogênio se combina com um componente mais pesado. Você pode escolher qualquer outro modelo da lista. Como o modelo de Wilson não consegue descrever duas fases líquidas, o assistente não o oferece para dados de LLE.

A tabela de parâmetros tem o valor inicial e os limites de cada parâmetro. Marque **Fixo** (*Fixed*) para manter um parâmetro no seu valor inicial, por exemplo alpha12 do NRTL em 0.3. Um bom valor inicial é importante, porque dois conjuntos diferentes de parâmetros podem descrever alguns pontos igualmente bem. Os botões abaixo da tabela ajudam nisso:

- **Estimar com UNIFAC** (*Estimate With UNIFAC*) e **Estimar com Modified UNIFAC (Dortmund)** (*Estimate With Modified UNIFAC (Dortmund)*): ajustam os parâmetros do modelo de atividade aos coeficientes de atividade que o UNIFAC prevê a partir da estrutura dos componentes.

- **Usar os Valores do Banco de Dados** (*Use the Databank Values*): usa os parâmetros que o banco de dados do DWSIM tem para o par, quando os tem.

- **Redefinir os Parâmetros** (*Reset the Parameters*): volta aos valores padrão e aos limites do modelo.

Com **Vapor ideal** (*Ideal vapor*) marcada, os coeficientes de fugacidade do vapor são iguais a 1 e toda a não idealidade fica no líquido; com a opção desmarcada, o Peng-Robinson calcula o vapor. Use os parâmetros na simulação com a mesma escolha. Para UNIQUAC e NRTL e dados em mais de uma temperatura, **Dependência de A12 e A21 com a temperatura** (*Temperature dependence of A12 and A21*) ajusta A12 e A21 como $A+B\,T$ ou $A+B\,T+C\,T^{2}$ , com T em K, a todos os pontos de todos os conjuntos de dados de uma só vez, e alpha12 permanece constante. Quando os dados são uma única tabela, o assistente primeiro ajusta os parâmetros em cada temperatura e passa uma reta ou uma parábola por eles, e o ajuste de todos os pontos parte daí. Quando há vários conjuntos de dados, $A+B\,T+C\,T^{2}$ parte de $A+B\,T$ . O resultado tem A, B e C dos dois parâmetros. Se os parâmetros ajustados a coeficientes de atividade em diluição infinita preveem dois líquidos onde os dados não os têm, um alpha12 livre pode ajudar.

#### Opções da regressão



<a id="fig:regression-options"></a>
![<span id="fig:regression-options" data-label="fig:regression-options"></span>As opções da regressão.](images/screens_regression/step5.png)

*Figura 5: <span id="fig:regression-options" data-label="fig:regression-options"></span>As opções da regressão.*



A regressão minimiza a soma dos desvios ao quadrado entre os valores que o modelo calcula e os medidos. Para dados de VLE, ela pode minimizar os desvios da temperatura ou pressão de bolha e da fração molar do vapor (recomendado), somente da temperatura ou pressão, ou somente da composição do vapor. Para dados de LLE, ela minimiza os desvios das composições dos dois líquidos e, para dados de SLE, os das temperaturas liquidus e solidus. Com **Desvios relativos** (*Relative deviations*) marcada, cada desvio é dividido pelo valor medido, para que os valores pequenos pesem tanto quanto os grandes. Com mais de um conjunto de dados, o assistente não mostra **Desvios relativos**, porque nesse caso os desvios de temperaturas e pressões são sempre relativos.

Os valores padrão servem para a maioria dos dados: IPOPT como otimizador, uma tolerância de 1E-5 e 250 iterações. Se o IPOPT não se afastar dos valores iniciais, o assistente continua com Limited Memory BFGS a partir deles e informa isso nos resultados. A lista de otimizadores também tem Truncated Newton, Nelder-Mead Simplex Downhill e os métodos estocásticos da biblioteca SwarmOps.

#### Execução



<a id="fig:regression-run"></a>
![<span id="fig:regression-run" data-label="fig:regression-run"></span>A execução da regressão, com a função objetivo em cada avaliação.](images/screens_regression/step6.png)

*Figura 6: <span id="fig:regression-run" data-label="fig:regression-run"></span>A execução da regressão, com a função objetivo em cada avaliação.*



Clique em **Executar a Regressão** (*Run the Regression*). Enquanto ela é executada, o gráfico acompanha a função objetivo em cada avaliação e o melhor valor até o momento, e o registro lista os parâmetros de cada avaliação. Você pode clicar em **Cancelar** (*Cancel*) a qualquer momento; o assistente mantém os melhores parâmetros encontrados até então. **Calcular com os Valores Iniciais** (*Calculate With the Initial Values*) calcula os pontos uma vez com os valores iniciais, sem o otimizador, para que você veja quão longe dos dados o modelo começa.

Se você alterar os dados, o modelo ou as opções depois de uma execução, o assistente pede que você execute a regressão de novo antes de prosseguir.

#### Resultados



<a id="fig:regression-results"></a>
![<span id="fig:regression-results" data-label="fig:regression-results"></span>Os resultados: os parâmetros, os desvios e o diagrama de fases.](images/screens_regression/step7.png)

*Figura 7: <span id="fig:regression-results" data-label="fig:regression-results"></span>Os resultados: os parâmetros, os desvios e o diagrama de fases.*



O resumo lista os parâmetros e, para cada grandeza medida, o desvio absoluto médio (AAD), o desvio relativo absoluto médio (AARD, em porcentagem, com as temperaturas em K) e o maior desvio com o seu ponto. Ele também avisa quando um parâmetro terminou em um dos seus limites, quando o otimizador usou todas as suas iterações, quando o modelo não conseguiu calcular alguns pontos e quando um desvio é grande.

Com mais de um conjunto de dados, o resumo lista os desvios de cada conjunto, e **Conjunto de dados** (*Data set*) escolhe o conjunto que o gráfico e a tabela mostram. Para coeficientes de atividade em diluição infinita, o gráfico os mostra em função da temperatura. Para azeótropos, ele mostra as temperaturas medidas e as temperaturas de bolha que o modelo calcula na composição e na pressão de cada azeótropo.

O gráfico mostra o diagrama de fases com os pontos medidos e as curvas do modelo, os valores que o modelo calcula contra os medidos, ou o desvio relativo de cada ponto. Para dados T-x-y, P-x-y e SLE, as curvas do diagrama de fases cobrem toda a faixa de composição. A tabela abaixo do gráfico lista os valores medidos e os calculados de cada ponto.

Para melhorar o ajuste, volte aos dados, ao modelo ou às opções com as etapas à esquerda e execute de novo. **Usar Estes Valores como Valores Iniciais** (*Use These Values as the Initial Values*) começa a próxima execução a partir dos parâmetros encontrados.

#### Uso dos resultados



<a id="fig:regression-use"></a>
![<span id="fig:regression-use" data-label="fig:regression-use"></span>O que Concluir (<em>Finish</em>) faz com os parâmetros.](images/screens_regression/step8.png)

*Figura 8: <span id="fig:regression-use" data-label="fig:regression-use"></span>O que Concluir (<em>Finish</em>) faz com os parâmetros.*



Marque o que **Concluir** (*Finish*) faz com os parâmetros:

- **Gravar os parâmetros em um pacote de propriedades do fluxograma** (*Write the parameters into a property package of the flowsheet*): esta opção aparece quando uma simulação está aberta e tem um pacote do modelo. O assistente grava apenas os parâmetros do par, e os outros pares mantêm os seus valores. Resolva o fluxograma de novo para usá-los.

- **Salvar o caso de regressão** (*Save the regression case*): salva os componentes, os dados, o modelo, as opções e o registro em um arquivo .dwrsd.

- **Adicionar os parâmetros a um banco de dados de parâmetros de interação (XML)** (*Add the parameters to an interaction parameter database (XML)*): um pacote de propriedades pode carregar os parâmetros desse arquivo no seu editor. Quando o arquivo já tem parâmetros do mesmo par e modelo, os novos tomam o seu lugar.

- **Exportar a tabela de pontos (CSV)** (*Export the table of points (CSV)*): salva os valores medidos e os calculados de cada ponto.

Quando o editor de um pacote de propriedades abriu o assistente para um par, o assistente começa com os componentes desse par e esse modelo, e Concluir envia os parâmetros de volta ao editor.

#### Busca de dados de equilíbrio de fases binários {#sub:regression-thermoml}

O botão **Buscar no Banco de Dados Local** (*Search the Local Database*) da etapa Dados Experimentais (*Experimental Data*) busca conjuntos de dados de equilíbrio de fases binários em uma cópia offline do arquivo NIST ThermoML. A primeira busca pede para baixar o banco de dados (cerca de 94 MB, 800 MB depois de instalado), que vai para `%LOCALAPPDATA%/DWSIM/PhaseEquilibrium`; depois disso, as buscas são offline.

A busca encontra os conjuntos de dados do par, filtrados pelo tipo de equilíbrio do assistente, e os lista por número de pontos, com o tipo de equilíbrio, as faixas de T e P, o método de medição e a citação (autores, periódico, ano e DOI). Quando você escolhe um conjunto de dados, os seus pontos vão para a tabela: temperatura, pressão e frações molares do líquido, e as frações molares do vapor no caso de dados de VLE.

