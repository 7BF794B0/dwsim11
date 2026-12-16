# Estrutura e configuração da simulação dinâmica

#### Configuração do modelo dinâmico

Um modelo dinâmico no DWSIM pode ser configurado a partir de um fluxograma resolvido no modo de estado estacionário. Além disso, cada Corrente de Matéria (*Material Stream*) de fronteira deve ter uma especificação de pressão ou de vazão. No modo dinâmico, uma operação unitária Válvula (*Valve*) conectada a essas correntes determina as relações pressão-vazão do resto do fluxograma à medida que os demais blocos de Operação Unitária (*Unit Operation*) são resolvidos em cada passo de tempo (Figura [1](#fig:dyn1)). O Assistente de Dinâmica (*Dynamics Wizard*, Seção [Assistente de Dinâmica](#sec:dynamics-wizard)) verifica esses requisitos e prepara o fluxograma para o modo dinâmico.



<a id="fig:dyn1"></a>
![<span id="fig:dyn1" data-label="fig:dyn1"></span>Exemplo de um fluxograma válido para o modo dinâmico. As duas correntes de fronteira estão conectadas a válvulas. A corrente de entrada tem uma especificação de vazão, enquanto a corrente de saída tem a pressão especificada.](images/screens60/dyn1.png)

*Figura 1: <span id="fig:dyn1" data-label="fig:dyn1"></span>Exemplo de um fluxograma válido para o modo dinâmico. As duas correntes de fronteira estão conectadas a válvulas. A corrente de entrada tem uma especificação de vazão, enquanto a corrente de saída tem a pressão especificada.*



#### Assistente de Dinâmica {#sec:dynamics-wizard}

O **Assistente de Dinâmica** (*Dynamics Wizard*) prepara uma simulação convergida em estado estacionário para o modo dinâmico. Ele lê a simulação, encontra o que o modelo dinâmico precisa, propõe uma alteração para cada constatação e aplica as alterações que você mantiver marcadas. Ele é aberto por Dinâmica \> Assistente de Dinâmica (*Dynamics \> Dynamics Wizard*) e pelo cartão Nova Simulação Dinâmica (*New Dynamic Simulation*) da tela de boas-vindas, e as interfaces Clássica e Multiplataforma mostram o mesmo assistente. Resolva a simulação em estado estacionário antes de abri-lo, porque o assistente obtém os tamanhos e os coeficientes de vazão sugeridos a partir do ponto de operação convergido.

As etapas são as seguintes. Se uma etapa não tiver nenhuma constatação, o assistente a oculta.

- **Verificação (*Check*):** O assistente resume as constatações e mostra os valores a partir dos quais calcula as suas sugestões: o tempo de residência alvo de um vaso, a abertura de projeto de uma válvula, o passo de integração e a duração da execução (Figura [2](#fig:dynwiz-check)). Se você alterar um valor, as etapas seguintes sugerem novos números, e **Examinar Novamente** (*Scan Again*) lê a simulação de novo.

- **Separadores (*Separators*):** Cada vaso e cada tanque recebe um tamanho, um nível normal e as malhas que mantêm a sua pressão e o seu nível (Figura [3](#fig:dynwiz-separators)). O assistente dimensiona o espaço de gás de um vaso pelo limite de Souders-Brown e o espaço de líquido pelo tempo de residência alvo no nível normal. Se você alterar a orientação, o diâmetro, o comprimento ou o nível, a tabela calcula de novo o tempo de residência e a carga de gás. A malha de pressão move a válvula da saída de gás, e a malha de nível move a válvula da saída de líquido. Se um vaso tiver uma terceira saída, para o líquido pesado, ele também recebe uma malha que mantém o nível da interface.

- **Válvulas (*Valves*):** No modo dinâmico, uma válvula calcula a sua vazão a partir das pressões nos seus dois lados, por isso cada válvula precisa de uma queda de pressão, de um coeficiente de vazão e de uma característica (Figura [4](#fig:dynwiz-valves)). Quando a queda em estado estacionário é pequena demais para dar à válvula autoridade sobre a vazão, o assistente propõe uma queda de projeto. Para um líquido, a queda de projeto é o maior valor entre 0.7 bar e 25 % da pressão manométrica de entrada e, para um gás, é o maior valor entre 0.5 bar e 10 % da pressão de entrada, enquanto a pressão de saída fica na metade da pressão de entrada ou acima dela. Em seguida, o assistente dimensiona o coeficiente de vazão (Kv) para que a válvula passe a vazão de estado estacionário na abertura de projeto, muda a válvula para o modo Kv e liga a sua característica: linear em uma saída de líquido que uma malha de nível move, e igual porcentagem nas outras válvulas. Quando uma saída de um separador ou de um tanque vai direto para um produto, o assistente insere uma válvula nela. Se você alterar uma pressão, a abertura ou o Kv, a tabela calcula o resto de novo.

- **Correntes (*Streams*):** No modo dinâmico, cada corrente mantém a sua pressão ou a sua vazão, e a rede calcula a outra. Uma alimentação mantém a sua vazão, e a unidade em que ela entra calcula a sua pressão. Um produto mantém a sua pressão, e a unidade da qual ele sai calcula a sua vazão. A tabela lista as alimentações, os produtos e as correntes intermediárias que mantêm a sua vazão, com a especificação que cada uma deve manter.

- **Holdup, Hidráulica, Controle e Integrador (*Holdup, Hydraulics, Control and Integrator*):** Estas etapas listam as outras constatações, uma por linha, com a configuração e o valor que o assistente propõe. A etapa Holdup compara os volumes de reatores, aquecedores, resfriadores, trocadores, máquinas e tambores de colunas com as vazões que passam por eles. A etapa Hidráulica dá uma condutância de vazão a aquecedores, trocadores, bombas e compressores. A etapa Controle lista os problemas das malhas de controle que a simulação já tem, e a etapa Integrador define o passo de integração, a duração e as variáveis que a execução registra.

- **Resumo (*Summary*):** O assistente lista as alterações que vai aplicar. Se **Executar um teste curto após aplicar as alterações** (*Run a short test after applying the changes*) estiver marcado, o assistente executa alguns passos de integração depois de aplicá-las.



<a id="fig:dynwiz-check"></a>
![<span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>A etapa Verificação (<em>Check</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_check.png)

*Figura 2: <span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>A etapa Verificação (<em>Check</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).*





<a id="fig:dynwiz-separators"></a>
![<span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>A etapa Separadores (<em>Separators</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_separators.png)

*Figura 3: <span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>A etapa Separadores (<em>Separators</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).*





<a id="fig:dynwiz-valves"></a>
![<span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>A etapa Válvulas (<em>Valves</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_valves.png)

*Figura 4: <span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>A etapa Válvulas (<em>Valves</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).*



Quando você clica em **Concluir** (*Finish*), o assistente aplica as alterações marcadas na ordem das etapas, resolve a simulação de novo em estado estacionário para que a execução dinâmica comece do novo ponto de operação e executa o teste. A etapa **Resultado** (*Result*) então lista as alterações que foram aplicadas, o resultado da solução em estado estacionário e o resultado do teste (Figura [5](#fig:dynwiz-result)). Se uma alteração falhar ou o teste parar com um erro, a etapa informa isso.

As válvulas que o assistente dimensiona têm a opção **Modo dinâmico: resolver vazões especificadas com a equação completa da válvula** (*Dynamic mode: solve flow specs with the full valve equation*) ligada, para que a execução dinâmica chegue às mesmas pressões do estado estacionário (Seção [Válvula](34-propriedades-dinamicas-das-operacoes-unitarias.md#sec:valve-dynamics)).



<a id="fig:dynwiz-result"></a>
![<span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>A etapa Resultado (<em>Result</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_result.png)

*Figura 5: <span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>A etapa Resultado (<em>Result</em>) do Assistente de Dinâmica (<em>Dynamics Wizard</em>).*



#### Conjuntos de eventos

Os eventos dinâmicos são mudanças de propriedades que ocorrem em um passo de tempo definido. Um grupo de eventos dinâmicos é chamado de Conjunto de Eventos (*Event Set*).

As mudanças de propriedade podem passar do estado anterior para o novo ’subitamente’ (mudança em degrau), linearmente, log-linearmente, log-linearmente inverso ou aleatoriamente entre os dois estados (o estado de referência e o estado definido pelo próprio evento).

#### Matrizes de causa e efeito

Uma matriz de causa e efeito contém os intertravamentos da planta. Cada item da matriz observa uma ou mais causas e, quando elas são verdadeiras, o item dispara e seus efeitos assumem o controle da planta até que o item seja liberado ou, se for com retenção, até que seja rearmado. Um cronograma executa a matriz indicada na sua configuração Matriz de Causa e Efeito (*Cause-and-Effect Matrix*), e o integrador avalia os itens após cada passo. O Simulador de Treinamento de Operadores (*Operator Training Simulator*) executa a mesma matriz como seus intertravamentos, e os estudos de HAZOP, LOPA e Gestão de Mudanças (*Management of Change*) a leem como as salvaguardas da planta.

Um item tem as seguintes configurações:

- **Causas:** uma causa **Alarme** (*Alarm*) é verdadeira enquanto o alarme LL, L, H ou HH de um indicador está ativo. Uma causa **Comparar** (*Compare*) compara uma propriedade de um objeto com um valor, nas unidades da causa (uma unidade vazia significa SI), e um indicador é comparado pela sua leitura. Uma causa **Item disparado** (*Item tripped*) é verdadeira enquanto outro item da mesma matriz está disparado, o que produz um disparo em cascata.

- **Lógica:** o item dispara quando todas as suas causas são verdadeiras, quando qualquer causa é verdadeira ou, com **Votação** (*Voting*), quando pelo menos o número de causas que o item exige é verdadeiro (2 para uma votação 2oo3).

- **Atraso:** as causas precisam permanecer verdadeiras por este número de segundos de tempo simulado antes que o item dispare.

- **Com retenção:** se o item é com retenção, ele permanece disparado até ser rearmado; caso contrário, ele é liberado quando suas causas deixam de ser verdadeiras. Um item novo é com retenção. Os itens de arquivos criados com versões anteriores não são com retenção, porque as primeiras matrizes eram liberadas junto com o seu alarme.

- **Botão de emergência:** a parada de emergência da sala de controle na janela do DWSIM 3D dispara o item.

- **Efeitos:** **Fechar válvula** (*Close valve*) e **Abrir válvula** (*Open valve*) levam uma válvula a 0 % ou 100 % e travam a sua haste, para que os controladores e o operador não possam movê-la enquanto o disparo durar. **Parar bomba** (*Stop pump*) mantém a velocidade alvo de uma bomba em zero, **Controlador em manual** (*Controller to manual*) coloca um controlador PID em manual com uma saída dada, e **Definir propriedade** (*Set property*) escreve um valor em uma propriedade a cada passo.

A aba Matrizes de Causa e Efeito (*Cause-and-Effect Matrices*) do Gerenciador de Dinâmica (*Dynamics Manager*) lista as matrizes e os seus itens. Na interface clássica, **Editar item...** (*Edit item...*) abre a janela onde você edita as causas e os efeitos de um item, e um clique duplo nas suas causas ou nos seus efeitos faz o mesmo. Na interface multiplataforma, o editor é a coluna à direita da aba. Quando uma execução termina, o log lista os itens que dispararam, com o instante do disparo e a sua primeira causa (a causa que completou o disparo). A Fluent API cria os mesmos itens com DefineCauseAndEffectMatrix, e os seus métodos ImportCauseAndEffect e ExportCauseAndEffect leem e escrevem as pastas de trabalho da próxima seção.

##### Pastas de trabalho do Excel das matrizes

**Exportar para o Excel...** (*Export to Excel...*) escreve todas as matrizes em uma pasta de trabalho, uma planilha por matriz, no formato de uma matriz de causa e efeito de uma planta: as causas ficam nas linhas, os efeitos ficam nas colunas e um X marca os efeitos de cada item. **Importar do Excel...** (*Import from Excel...*) lê uma pasta de trabalho no mesmo formato. Antes de alterar o fluxograma, o DWSIM lista as matrizes que encontrou e os problemas, com a planilha e a célula de cada um, e, se a pasta de trabalho tiver erros, o DWSIM não a importa. Uma matriz com o mesmo nome de uma matriz do fluxograma substitui os itens dela. Um item que mantém o seu nome mantém a sua identidade, de modo que os estudos de LOPA continuam encontrando as suas SIFs. Uma planilha tem o seguinte formato:

- **Nome da matriz:** a célula B1 contém o nome da matriz. Se B1 estiver vazia, o DWSIM usa o nome da planilha.

- **Efeitos:** cada efeito é uma coluna, a partir da coluna O. A linha 1 contém o tipo de efeito (Close valve, Open valve, Stop pump, Controller to manual ou Set property), a linha 2 contém o tag do objeto, a linha 3 contém a propriedade de um efeito Set property, a linha 4 contém o valor de um efeito Set property ou Controller to manual, e a linha 5 contém as suas unidades.

- **Causas:** a linha 6 contém os títulos e, a partir da linha 7, cada linha é uma causa. As colunas A a G contêm o item e as suas configurações: o nome, ativado (Yes ou No), a lógica (All, Any ou uma votação como 2oo3), o atraso em segundos, a retenção, o botão de emergência e as anotações. As colunas H a N contêm a causa: o seu tipo (Alarm, Compare ou Item tripped), o tag do objeto (ou o nome do item, para Item tripped), a propriedade, o operador (\>, \>=, \<, \<=, = ou \<\>), o valor, as unidades e o alarme (LL, L, H ou HH).

- **Várias causas:** se a célula do item de uma linha estiver vazia, a linha acrescenta uma causa ao item acima dela. Se o tipo de uma causa estiver vazio, o DWSIM lê um alarme quando a linha tem um nível de alarme, e uma comparação quando ela tem um operador ou um valor.

- **Marcas:** um X em uma coluna de efeito de qualquer linha de um item torna o efeito parte do item, assim como qualquer outra marca, exceto 0, No e -. Se uma coluna depois dos efeitos estiver vazia nas linhas 1 e 2, o DWSIM não a altera, de modo que ela pode conter comentários.

O DWSIM lê as palavras-chave da pasta de trabalho (os tipos de causas e de efeitos, All, Any, Yes e No) em inglês, qualquer que seja o idioma da interface. Se você deixar vazia a célula de retenção de um item, o item importado será com retenção.

#### Integradores

Os integradores são os componentes responsáveis por executar o fluxograma sequencialmente em uma simulação dinâmica. Eles podem ser configurados para rodar durante um tempo especificado, em intervalos fixos, e acionam os solvers de balanço de massa e de energia conforme a preferência do usuário.

##### Variáveis monitoradas

Cada integrador pode ter um conjunto de variáveis monitoradas, isto é, um conjunto de propriedades de objetos cujos valores são armazenados após cada passo de integração. Os valores das variáveis monitoradas podem ser exportados para visualização posterior na Planilha (*Spreadsheet*).

#### Cronogramas

O Cronograma (*Schedule*) é um conjunto de definições que, em conjunto, pode ser considerado um *estudo de caso* no contexto de uma simulação dinâmica. Para que um cronograma seja executado, os seguintes itens devem estar definidos:

- Integrador Associado (*Associated Integrator*) (obrigatório)

- Conjunto de Eventos (*Event Set*) (opcional)

- Matriz de Causa e Efeito (*Cause-and-Effect Matrix*) (opcional)

- Estado Inicial do Fluxograma (*Initial Flowsheet State*) (opcional)

Um cronograma pode ser executado na janela **Controles do Integrador** (*Integrator Controls*). Depois que um cronograma é executado, os resultados (os valores das variáveis monitoradas em cada passo) podem ser copiados para uma nova planilha.

