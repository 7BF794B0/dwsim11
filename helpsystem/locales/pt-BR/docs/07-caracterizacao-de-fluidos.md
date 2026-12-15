# Caracterização de fluidos

O assistente Caracterização de Fluidos (*Fluid Characterization*) gera os pseudocomponentes de um fluido a partir de uma análise dele: as propriedades globais de uma fração plus (C7+), uma curva de destilação, uma tabela de cortes ou um ensaio salvo. Ele também divide um polímero em cortes da sua distribuição de massa molar, monta um copolímero para o PC-SAFT e, com o pacote Asfaltenos (PC-SAFT), caracteriza um óleo a partir da sua análise SARA. Ele é um assistente, igual nas interfaces Clássica e Multiplataforma, e substitui as janelas de caracterização C7+, de caracterização por curva de destilação, de tabela de pseudocomponentes, de gerenciador de ensaios de petróleo, de caracterização de polímeros e de caracterização de asfaltenos das versões anteriores.

Abra-o de uma destas maneiras:

- com **Ferramentas \> Caracterização de Fluidos** (*Tools \> Fluid Characterization*) de uma simulação, nas duas interfaces;

- com os botões do grupo Frações de Petróleo (*Petroleum Fractions*) nas configurações de componentes da simulação, que o abrem nas propriedades globais, em um ensaio salvo ou em uma curva de destilação;

- com **Frações de petróleo (C7+)** (*Petroleum Fractions (C7+)*) e **Frações de petróleo a partir de curvas de destilação** (*Petroleum Fractions From Distillation Curves*) na etapa Componentes (*Compounds*) do assistente Nova Simulação (*New Simulation*).

As etapas aparecem no lado esquerdo do assistente e dependem do ponto de partida. Depois que você tiver visto uma etapa, pode voltar a ela com um clique no seu nome, alterar os dados e ver os pseudocomponentes de novo. Nada muda na simulação até que você clique em **Concluir** (*Finish*) na última etapa.

#### Ponto de partida



<a id="fig:fluid-start"></a>
![<span id="fig:fluid-start" data-label="fig:fluid-start"></span>Os pontos de partida do assistente Caracterização de Fluidos (<em>Fluid Characterization</em>).](images/screens_fluid/start.png)

*Figura 1: <span id="fig:fluid-start" data-label="fig:fluid-start"></span>Os pontos de partida do assistente Caracterização de Fluidos (<em>Fluid Characterization</em>).*



Escolha o que você sabe sobre o fluido:

- **Propriedades Globais de uma Fração Plus (*Bulk Properties of a Plus Fraction*):** a massa molar, a densidade relativa ou o ponto de ebulição médio de uma fração C7+. O assistente a divide em pseudocomponentes com distribuições gama dessas propriedades (Whitson).

- **Curva de Destilação (*Distillation Curve*):** uma curva TBP (ASTM D2892), ASTM D86, D1160, D2887 ou EFV, que o assistente converte em uma curva TBP e divide em pseudocomponentes.

- **Tabela de Pseudocomponentes (*Table of Pseudocomponents*):** uma linha por pseudocomponente, com o que você sabe dele. As correlações estimam o que a linha deixa vazio.

- **Ensaio Salvo (*Saved Assay*):** um ensaio que uma caracterização salvou na simulação, ou um arquivo de ensaio (.dwasf). As etapas seguintes mostram os dados dele, e você pode alterá-los antes da caracterização.

- **Polímero (*Polymer*):** cortes de um polímero ao longo da sua distribuição de massa molar, ou um copolímero de duas unidades repetitivas.

- **Óleo SARA para Asfaltenos (*SARA Oil for Asphaltenes*):** este ponto de partida aparece quando o pacote Asfaltenos (PC-SAFT) está instalado, e ele é descrito no fim desta seção.

#### Propriedades globais



<a id="fig:fluid-bulk"></a>
![<span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>As propriedades globais de uma fração plus.](images/screens_fluid/bulk.png)

*Figura 2: <span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>As propriedades globais de uma fração plus.*



Informe pelo menos a massa molar, a densidade relativa ou o ponto normal de ebulição médio da fração plus. Quanto mais delas você informar, melhor será a divisão; a densidade relativa é a mais útil, e as viscosidades em duas temperaturas ajudam na viscosidade do óleo. Quando você informa apenas o ponto de ebulição, o assistente resolve simultaneamente a massa molar e a densidade relativa de cada corte.

A distribuição começa na massa molar, na densidade relativa e no ponto de ebulição do componente mais leve que a fração plus pode conter, 80, 0.7 e 333 K por padrão, valores adequados a uma fração C7+. A análise PNA da fração é opcional; quando você a informa, todos os pseudocomponentes recebem as mesmas frações de parafínicos, naftênicos e aromáticos.

#### Curva de destilação



<a id="fig:fluid-curve"></a>
![<span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Uma curva de destilação colada no assistente.](images/screens_fluid/curve.png)

*Figura 3: <span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Uma curva de destilação colada no assistente.*



Escolha a curva e a base da fração destilada (volume de líquido, mol ou massa) e digite os pontos. Você também pode colá-los com **Colar da Área de Transferência** (*Paste From the Clipboard*), por exemplo a partir de uma planilha, ou importá-los de um arquivo XLSX, CSV ou de texto. O assistente lê os títulos das colunas de um arquivo (Distilled, T, MW, SG e assim por diante, com a unidade entre parênteses, como em "T (C)"); quando um arquivo não tem títulos, ele lê as colunas na ordem da tabela.

A coluna de temperatura é obrigatória, e as outras colunas são opcionais:

- **Massa molar e SG:** quando a curva fornece esses valores, o assistente os interpola no meio de cada corte em vez de estimá-los. A coluna SG pode conter a densidade a 20 C (d20).

- **Viscosidades 1 e 2:** viscosidades cinemáticas nas duas temperaturas informadas abaixo da tabela.

- **P, N e A:** a análise PNA dos pontos, interpolada no meio de cada corte.

O K de Watson (*Watson K*) da amostra leva uma curva D1160 de 10 mmHg à pressão atmosférica. A massa molar e o grau API da amostra são opcionais: quando você os informa, o assistente ajusta a escala das massas molares e das densidades relativas dos cortes para que a amostra tenha esses valores. Uma curva EFV é convertida em D86 e depois em TBP, e a conversão precisa da densidade relativa da amostra, que vem do grau API, da coluna SG ou, quando nenhum dos dois é informado, de um valor padrão de 0.85.

#### Frações leves e contaminantes



<a id="fig:fluid-lightends"></a>
![<span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>As frações leves de um petróleo.](images/screens_fluid/lightends.png)

*Figura 4: <span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>As frações leves de um petróleo.*



Um ensaio de petróleo informa as frações leves separadamente da curva de destilação: uma lista curta de componentes reais, dos inertes e do metano aos pentanos, cada um com uma fração do petróleo inteiro. Elas são apenas alguns por cento, mas definem o início do flash, de modo que um petróleo caracterizado apenas pela curva não gera o gás que o petróleo real gera. Adicione uma linha por componente, com a sua porcentagem no fluido inteiro, e escolha a base das porcentagens (mol, massa ou volume de líquido). A composição definida de uma fração plus entra na mesma lista.

Quando a curva abrange apenas o material que restou depois que as frações leves foram removidas, os pseudocomponentes são reduzidos à parcela que as frações leves deixam para eles. Quando a curva foi levantada com o petróleo inteiro, marque **A curva inclui as frações leves** (*The curve covers the light ends*), para que os cortes comecem acima delas e o mesmo material não seja contado duas vezes; nesse caso, as frações leves precisam estar na base da curva. O assistente recusa um componente que ferve acima dos heptanos, um pseudocomponente ou um componente informado duas vezes, e ele avisa você quando há um componente entre os pentanos e os heptanos.

Os contaminantes do fluido inteiro são opcionais: enxofre, nitrogênio e enxofre mercaptídico, níquel, vanádio, ferro e sódio, o resíduo de carbono Conradson, os asfaltenos e o número de acidez total. O assistente os distribui entre os pseudocomponentes pelo ponto de ebulição, com mais enxofre e metais nos cortes pesados e mais mercaptanas nos leves. As operações unitárias de refino leem esses valores, junto com a análise PNA dos pseudocomponentes. Uma tabela de pseudocomponentes também recebe os contaminantes do fluido inteiro.

#### Cortes



<a id="fig:fluid-cuts"></a>
![<span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>A curva TBP ajustada e os cortes.](images/screens_fluid/cuts.png)

*Figura 5: <span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>A curva TBP ajustada e os cortes.*



O assistente converte a curva em uma curva TBP (Riazi para D86, Daubert para D2887, Wauquier e Maxwell-Bonnell para D1160), ajusta um polinômio a ela e a divide em um número de cortes de mesma faixa de temperatura ou nas temperaturas que você informar. Cada corte se torna um pseudocomponente com o ponto de ebulição do meio do corte. O gráfico mostra os pontos convertidos, a curva ajustada e o meio de cada corte.

#### Correlações

Escolha as correlações que estimam as propriedades dos pseudocomponentes: a massa molar (Winn, Riazi, Lee-Kesler ou Farah), a densidade relativa e a viscosidade dos cortes quando a curva não as fornece, a temperatura e a pressão críticas (Riazi-Daubert, Riazi 2005, Lee-Kesler, Farah, Twu ou o método de Riazi ponderado pela análise PNA) e o fator acêntrico (Lee-Kesler ou Korsten). As correlações que já vêm escolhidas servem para a maioria das frações de petróleo. As correlações de Farah obtêm o ponto crítico a partir das viscosidades dos cortes, por isso servem para frações com viscosidades medidas.

O assistente também pode ajustar o fator acêntrico de cada pseudocomponente para que o pacote de propriedades da simulação reproduza o ponto de ebulição dele, e o parâmetro de Rackett para que o pacote reproduza a densidade relativa dele. Ele sempre ajusta a translação de volume das equações de Peng-Robinson e Soave-Redlich-Kwong à densidade relativa.

#### Tabela de pseudocomponentes

Digite, cole ou importe uma linha por pseudocomponente: o nome, a fração molar no fluido (opcional) e pelo menos a massa molar, o ponto de ebulição ou a densidade relativa. A temperatura e a pressão críticas, o fator acêntrico e a análise PNA são opcionais. Os valores que uma linha fornece são mantidos, e as correlações estimam os demais. Quando as linhas não fornecem frações molares, a corrente recebe frações molares iguais.

#### Polímero



<a id="fig:fluid-polymer"></a>
![<span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Os cortes de um polímero.](images/screens_fluid/polymer.png)

*Figura 6: <span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Os cortes de um polímero.*



Para dividir um polímero em cortes, escolha o polímero base (um componente cuja fórmula termina em n), a sua massa molar média numérica, a sua polidispersidade, o número de cortes e a distribuição (Schulz-Zimm ou log-normal). Os cortes compartilham o número CAS do polímero base, de modo que o PC-SAFT reutiliza os parâmetros de segmento dele, e apenas a massa molar, e com ela o número de segmentos, muda de um corte para outro. As massas molares médias numérica e ponderal dos cortes coincidem com as da distribuição.

Para montar um copolímero, escolha as duas unidades repetitivas, a fração mássica da segunda, a massa molar média numérica do copolímero e a sequência (aleatória ou alternada). A simulação precisa de um pacote de propriedades PC-SAFT, e Concluir (*Finish*) passa a todos os pacotes PC-SAFT da simulação a composição e a sequência do copolímero.

#### Revisão



<a id="fig:fluid-review"></a>
![<span id="fig:fluid-review" data-label="fig:fluid-review"></span>Os pseudocomponentes de uma curva de destilação.](images/screens_fluid/review.png)

*Figura 7: <span id="fig:fluid-review" data-label="fig:fluid-review"></span>Os pseudocomponentes de uma curva de destilação.*



A revisão mostra os pseudocomponentes com as suas frações molares, pontos de ebulição, densidades relativas, massas molares, pontos críticos, fatores acêntricos e viscosidades, e um gráfico das frações molares em função do ponto de ebulição. Para um ensaio, a verificação de qualidade abaixo da tabela compara a massa molar, a densidade relativa, o grau API, o ponto de ebulição e as viscosidades do ensaio com as do fluido caracterizado, e ela lista as frações leves. Para alterar os pseudocomponentes, volte aos dados ou às correlações.

#### Uso do resultado



<a id="fig:fluid-use"></a>
![<span id="fig:fluid-use" data-label="fig:fluid-use"></span>O que Concluir (<em>Finish</em>) faz com os pseudocomponentes.](images/screens_fluid/use.png)

*Figura 8: <span id="fig:fluid-use" data-label="fig:fluid-use"></span>O que Concluir (<em>Finish</em>) faz com os pseudocomponentes.*



Escolha o que Concluir faz com os pseudocomponentes:

- **Adicionar os pseudocomponentes à simulação (*Add the pseudocomponents to the simulation*):** os pseudocomponentes e as frações leves vão para os componentes da simulação e para todas as correntes de matéria.

- **Adicionar uma corrente de matéria com o fluido (*Add a material stream with the fluid*):** uma nova corrente recebe a composição do fluido, na temperatura, na pressão e na vazão mássica que você informar, com os contaminantes dos pseudocomponentes.

- **Salvar o ensaio na simulação (*Save the assay in the simulation*):** o ensaio guarda os dados, as frações leves e os contaminantes, para que você possa partir dele de novo com **Ensaio Salvo** (*Saved Assay*).

- **Salvar o ensaio em um arquivo (*Save the assay to a file*):** um arquivo de ensaio (.dwasf) que outra simulação pode abrir.

- **Adicionar os pseudocomponentes a um banco de dados de componentes (XML) (*Add the pseudocomponents to a compound database (XML)*):** um banco de dados do usuário que as configurações de componentes podem carregar.

Os pseudocomponentes só ficam disponíveis na simulação à qual foram adicionados, a menos que você os adicione a um banco de dados de componentes.

#### Óleo SARA para asfaltenos



<a id="fig:fluid-sara"></a>
![<span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>O óleo SARA do pacote Asfaltenos (PC-SAFT).](images/screens_fluid/sara.png)

*Figura 9: <span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>O óleo SARA do pacote Asfaltenos (PC-SAFT).*



Com o pacote Asfaltenos (PC-SAFT) (Patreon, Premium+), o assistente caracteriza um óleo a partir da composição do seu gás e da análise SARA do seu óleo de tanque, como descrito no capítulo do pacote. Os componentes leves vêm da lista de componentes da simulação, por isso adicione-os lá primeiro. Informe a composição do gás do fluido vivo, ou a do gás do separador com a razão gás/óleo, os saturados, aromáticos, resinas e asfaltenos do óleo de tanque, a sua massa molar e, opcionalmente, a sua densidade, e os dados do asfalteno. A segunda etapa mostra os pseudocomponentes e os seus parâmetros PC-SAFT. Concluir (*Finish*) os adiciona à simulação, adiciona o pacote Asfaltenos (PC-SAFT) quando a simulação não o tem e adiciona a corrente de óleo vivo quando você informa o nome dela. Você também pode partir de um arquivo de caso de asfaltenos (.dwasph).

