# Criador de Compostos

O Criador de Compostos (*Compound Creator*) cria os compostos que os bancos de dados não têm: uma molécula a partir da sua estrutura ou das propriedades que você conhece, um composto importado de uma fonte, uma cópia de um composto do banco de dados que você altera, um sólido, uma biomassa ou um black oil. Ele é um assistente, o mesmo nas interfaces Clássica e Multiplataforma, e substitui o Criador de Compostos, a janela de criação de novo sólido (*Create New Solid*), os criadores de compostos de biomassa e de black oil e as janelas de importação de compostos das versões anteriores.

Abra-o de uma destas maneiras:

- pelo cartão **Componentes e Dados** (*Compounds and Data*) da tela de boas-vindas;

- por **Arquivo \> Novo Estudo do Criador de Compostos** (*File \> New Compound Creator Study*), **Arquivo \> Assistente do Criador de Compostos** (*File \> Compound Creator Wizard*) ou **Ferramentas \> Assistente do Criador de Compostos** (*Tools \> Compound Creator Wizard*) de uma simulação na interface Clássica, e por **Ferramentas \> Criar Composto** (*Tools \> Create Compound*) de uma simulação na interface Multiplataforma;

- pelos botões de importação de compostos das configurações da simulação (Thermo e Chemicals (*Thermo and Chemicals*), fontes online, banco de dados local ThermoData), que o abrem nessa fonte, e pelos itens de **Adicionar de outras fontes** (*Add From Other Sources*) na etapa de compostos do assistente Nova Simulação (*New Simulation*);

- ao abrir um arquivo de estudo (.dwcsd2, ou os arquivos binários .dwcsd das versões anteriores), ou um arquivo de composto (.json), com **Arquivo \> Abrir** (*File \> Open*).

As etapas aparecem no lado esquerdo do assistente e dependem do tipo de composto. Depois que você tiver visto uma etapa, pode voltar a ela clicando no seu nome. Fora do assistente, nada é alterado até que você clique em **Concluir** (*Finish*) na última etapa. Quando o assistente é aberto sobre uma simulação, Concluir pode adicionar o composto a ela.

#### Ponto de partida



<a id="fig:compound-start"></a>
![<span id="fig:compound-start" data-label="fig:compound-start"></span>O ponto de partida do Criador de Compostos (<em>Compound Creator</em>).](images/screens_compound/step1.png)

*Figura 1: <span id="fig:compound-start" data-label="fig:compound-start"></span>O ponto de partida do Criador de Compostos (<em>Compound Creator</em>).*



Escolha o que você sabe sobre o composto:

- **A Partir da Estrutura** (*From the Structure*): digite o SMILES da molécula ou conte os seus grupos. O criador estima as constantes e as propriedades a partir dos grupos.

- **A Partir de Propriedades Conhecidas** (*From Known Properties*): digite a massa molar, o ponto de ebulição, o ponto crítico e o que mais você souber, e o criador estima o restante.

- **Importar de uma Fonte** (*Import from a Source*): pesquise o banco de dados local de compostos puros, o Cheméo ou as bibliotecas Thermo e Chemicals (*Thermo and Chemicals*), ou leia um composto de um arquivo JSON.

- **Copiar um Composto do Banco de Dados** (*Copy a Databank Compound*): parta de um composto dos bancos de dados e altere o que você precisar, por exemplo o seu nome ou uma das suas equações.

- **Um Sólido** (*A Solid*), **Uma Biomassa** (*A Biomass*) e **Um Black Oil** (*A Black Oil*): os tipos de composto que têm uma etapa própria, descrita adiante.

- **Abrir um Estudo Salvo** (*Open a Saved Study*): continue um composto que você salvou como estudo.

#### Fonte



<a id="fig:compound-source"></a>
![<span id="fig:compound-source" data-label="fig:compound-source"></span>A pesquisa em uma fonte.](images/screens_compound/source.png)

*Figura 2: <span id="fig:compound-source" data-label="fig:compound-source"></span>A pesquisa em uma fonte.*



Esta etapa aparece quando você importa um composto ou copia um. Para importar, escolha a fonte, digite um nome, um número CAS ou uma fórmula e clique em **Pesquisar** (*Search*). Em seguida, escolha o composto nos resultados e clique em **Importar o Composto Selecionado** (*Import the Selected Compound*). Para ler um arquivo JSON, escolha **Arquivo JSON** (*JSON file*) como fonte e selecione o arquivo. Para copiar um composto do banco de dados, escolha-o na lista, que você pode pesquisar por nome, número CAS ou fórmula.

O banco de dados local de compostos puros (ThermoData) é uma cópia offline dos dados experimentais de compostos puros do NIST ThermoML Archive. Na primeira vez em que você o usar, baixe-o com **Baixar o Banco de Dados** (*Download the Database*). Para o composto que você escolher, o criador toma o melhor registro de cada propriedade (um ajuste fornecido pela fonte, depois o registro com mais pontos, depois a publicação mais recente), ajusta uma equação de pressão de vapor DIPPR-101 aos pontos quando há pontos suficientes e obtém o SMILES do PubChem quando o registro não tem um.

Os valores que uma fonte fornece são mantidos como estão, e o criador estima os demais nas próximas etapas. Se uma fonte guarda os coeficientes das suas equações nas suas próprias unidades (ChemSep ou KDB, cuja densidade do líquido está em kmol/m3), o criador os converte para as unidades de um composto do usuário, e avisa você quando não consegue identificar as unidades de uma fonte.

#### Identificação

Digite o nome do composto e, quando você os tiver, o seu número CAS, a sua fórmula e um comentário. A simulação e os pacotes de propriedades reconhecem o composto pelo nome, portanto o nome precisa ser diferente dos nomes dos compostos do banco de dados. Quando o composto tem grupos, o criador escreve a fórmula a partir deles.

#### Estrutura



<a id="fig:compound-structure"></a>
![<span id="fig:compound-structure" data-label="fig:compound-structure"></span>Os grupos da estrutura da molécula.](images/screens_compound/step3.png)

*Figura 3: <span id="fig:compound-structure" data-label="fig:compound-structure"></span>Os grupos da estrutura da molécula.*



Os grupos da molécula fornecem as estimativas das constantes e os parâmetros dos modelos UNIFAC. Digite o SMILES da molécula e clique em **Encontrar os Grupos no SMILES** (*Find the Groups in the SMILES*): o criador divide a molécula nos grupos do UNIFAC, dos dois modelos UNIFAC Modificado (Dortmund e NIST) e de Joback, e informa quais deles cobrem a molécula inteira. **Obter os Grupos do DDB** (*Get the Groups from the DDB*) lê os grupos UNIFAC e UNIFAC Modificado do composto no Dortmund Data Bank pelo seu número CAS, pela internet.

As tabelas de grupos mostram a contagem de cada grupo, e você pode alterá-las ou digitar os grupos de uma molécula sem SMILES. Escolha a tabela na lista **Grupos** (*Groups*) e marque **Mostrar apenas os grupos da molécula** (*Show only the groups of the molecule*) para ocultar os demais. A tabela de Joback mostra os grupos que vêm da estrutura, e você pode adicionar grupos a eles. A última tabela adiciona os átomos que os grupos não têm.

Quando a molécula tem um SMILES, os grupos de Joback vêm dele, porque o SMILES distingue os carbonos de anel; caso contrário, eles vêm dos grupos UNIFAC, como nas versões anteriores. O método de Joback cobre carbono, hidrogênio, oxigênio, nitrogênio, enxofre e os halogênios. Se houver outros átomos, o criador não estima as constantes a partir dos grupos, a menos que você marque **Estimar as constantes mesmo quando o método de Joback não cobre todos os átomos** (*Estimate the constants even when the Joback method doesn’t cover every atom*).

#### Constantes



<a id="fig:compound-constants"></a>
![<span id="fig:compound-constants" data-label="fig:compound-constants"></span>As constantes do composto.](images/screens_compound/step4.png)

*Figura 4: <span id="fig:compound-constants" data-label="fig:compound-constants"></span>As constantes do composto.*



A tabela lista as constantes do composto, nas unidades de temperatura e pressão que você escolhe acima dela. Se a caixa **Estimar** (*Estimate*) estiver marcada, o criador estima o valor. Quando você digita um valor, a caixa é desmarcada, o valor é mantido e as estimativas que dependem dele passam a usá-lo. A coluna **Origem** (*Origin*) indica se um valor foi estimado, digitado ou importado (com o nome da fonte).

As estimativas são as do método de Joback para o ponto de ebulição, a temperatura, a pressão e a compressibilidade críticas, o ponto de fusão, a entalpia de fusão e as entalpias e energias de Gibbs de formação. O fator acêntrico vem do ponto de ebulição e do ponto crítico pela correlação de Lee-Kesler, e os parâmetros de Chao-Seader vêm dos mesmos valores. Os parâmetros de volume e área do UNIQUAC são as somas dos parâmetros dos grupos UNIFAC. **Estimar Todos os Valores Novamente** (*Estimate Every Value Again*) marca todas as caixas e estima todos os valores a partir dos grupos.

#### Propriedades dependentes da temperatura



<a id="fig:compound-tdep"></a>
![<span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Uma equação de pressão de vapor ajustada a pontos medidos.](images/screens_compound/step5.png)

*Figura 5: <span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Uma equação de pressão de vapor ajustada a pontos medidos.*



Escolha uma propriedade na lista: a pressão de vapor, as capacidades caloríficas de gás ideal e do líquido, a densidade, a viscosidade e a condutividade térmica do líquido, e a densidade e a capacidade calorífica do sólido. Para cada uma, escolha a origem dos valores:

- **Estimar** (*Estimate*): o motor de cálculo estima a propriedade (Lee-Kesler para a pressão de vapor, Rackett para a densidade do líquido, Rowlinson-Bondi para a capacidade calorífica do líquido), e o criador estima a capacidade calorífica de gás ideal a partir dos grupos de Joback e a densidade do sólido a partir da densidade do líquido no ponto de fusão.

- **Digitar os coeficientes** (*Type the coefficients*): escolha uma das equações do DWSIM, ou escreva uma expressão em T, e digite os coeficientes A a E. A equação retorna a propriedade nas unidades de um composto do usuário (Pa, J/(kmol.K), kg/m3 para a densidade do líquido, kmol/m3 para a densidade do sólido, Pa.s, W/(m.K)).

- **Ajustar a pontos** (*Fit to points*): digite ou cole os pontos medidos, ou importe-os de uma planilha ou de um arquivo de texto, e clique em **Ajustar a Equação** (*Fit the Equation*). O criador ajusta a equação do DWSIM adequada à propriedade (101 para a pressão de vapor e a viscosidade do líquido, 105 para a densidade do líquido e um polinômio para as demais) e mostra o desvio médio em relação aos pontos.

O gráfico mostra a curva da propriedade e, no caso de um ajuste, os pontos medidos.

#### Sólido, biomassa e black oil



<a id="fig:compound-blackoil"></a>
![<span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Os dados de um black oil.](images/screens_compound/blackoil.png)

*Figura 6: <span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Os dados de um black oil.*



Estes três tipos de composto têm uma etapa própria no lugar da estrutura, das constantes e das propriedades dependentes da temperatura:

- **Sólido** (*Solid*): a massa molar, a densidade, a capacidade calorífica e a entalpia e a energia de Gibbs de formação. O composto tem um ponto de fusão, um ponto de ebulição e um ponto crítico muito acima de qualquer temperatura de processo, portanto ele não funde nem vaporiza em um processo.

- **Biomassa** (*Biomass*): a fórmula elementar (C, H, O, N e S), o tipo de biomassa, os C-mols por mol e os valores cinéticos padrão de que os biorreatores partem. A etapa mostra a massa molar, o grau de redução e a entalpia de formação que resultam da fórmula.

- **Black Oil:** o grau API do óleo, a densidade relativa do gás, a razão gás-óleo, o BSW (fração de água), dois pontos opcionais da viscosidade do óleo e os pontos PVT de laboratório que calibram as correlações do pacote de propriedades Black Oil. **Calibrar com os Dados de Laboratório** (*Calibrate With the Lab Data*) ajusta os multiplicadores de Rs, Bo, do ponto de bolha e da viscosidade do óleo.

#### Revisão



<a id="fig:compound-review"></a>
![<span id="fig:compound-review" data-label="fig:compound-review"></span>A revisão do composto.](images/screens_compound/step6.png)

*Figura 7: <span id="fig:compound-review" data-label="fig:compound-review"></span>A revisão do composto.*



A revisão mostra os principais valores do composto e a origem de cada propriedade dependente da temperatura, e lista as verificações do composto: uma massa molar que não corresponde à fórmula, um ponto crítico que parece copiado de outro composto, uma capacidade calorífica que está faltando, um ajuste que não teve sucesso, e assim por diante. As verificações não impedem que você continue. Para comparar o composto com um composto do banco de dados, escolha um na lista: o gráfico mostra as curvas dos dois, para a propriedade que a etapa anterior mostra.

#### Uso do composto



<a id="fig:compound-use"></a>
![<span id="fig:compound-use" data-label="fig:compound-use"></span>O que Concluir (<em>Finish</em>) faz com o composto.](images/screens_compound/step7.png)

*Figura 8: <span id="fig:compound-use" data-label="fig:compound-use"></span>O que Concluir (<em>Finish</em>) faz com o composto.*



Escolha o que Concluir faz com o composto:

- **Adicionar o composto à simulação** (*Add the compound to the simulation*): o composto vai para os compostos da simulação sobre a qual o assistente foi aberto, e para todas as correntes de matéria. Se a simulação tiver um composto com esse nome, os valores dele são substituídos, e as correntes o mantêm.

- **Salvar o composto como um arquivo JSON** (*Save the compound as a JSON file*): qualquer simulação pode carregar o arquivo nas configurações de compostos.

- **Adicionar o composto a um banco de dados do usuário (XML)** (*Add the compound to a user database (XML)*): se o arquivo tiver um composto com o mesmo nome, ele é substituído.

- **Manter o composto para as próximas sessões** (*Keep the compound for the next sessions*): o DWSIM carrega o composto com os bancos de dados toda vez que inicia, a partir da pasta addcomps.

- **Salvar o estudo** (*Save the study*): o estudo guarda os grupos, os pontos e as escolhas do criador, para que você possa abri-lo novamente e alterar o composto.

Por padrão, uma biomassa e um black oil são mantidos para as próximas sessões. Nas versões anteriores, o DWSIM precisava reiniciar antes de poder usá-los; agora Concluir também os adiciona à simulação aberta.

