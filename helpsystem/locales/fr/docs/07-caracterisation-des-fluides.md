# Caractérisation des fluides

L’assistant Caractérisation des fluides (*Fluid Characterization*) crée les pseudo-composés d’un fluide à partir de son analyse: les propriétés globales d’une fraction plus (C7+), une courbe de distillation, un tableau de coupes ou une analyse enregistrée. Il divise aussi un polymère en coupes de sa distribution de masse molaire, construit un copolymère pour PC-SAFT et, avec le paquet Asphaltènes (PC-SAFT), caractérise une huile à partir de son analyse SARA. C’est un assistant, identique dans l’interface classique et dans l’interface multiplateforme, et il remplace les fenêtres des versions précédentes pour la caractérisation C7+, la caractérisation par courbe de distillation, le tableau de pseudo-composés en bloc, le gestionnaire d’analyses pétrolières, la caractérisation des polymères et la caractérisation des asphaltènes.

Ouvrez-le de l’une des façons suivantes:

- avec **Outils \> Caractérisation des fluides** (*Tools \> Fluid Characterization*) dans une simulation, dans les deux interfaces;

- avec les boutons du groupe Fractions pétrolières (*Petroleum Fractions*) dans les paramètres des composés de la simulation, qui l’ouvrent sur les propriétés globales, sur une analyse enregistrée ou sur une courbe de distillation;

- avec **Fractions pétrolières (C7+)** (*Petroleum Fractions (C7+)*) et **Fractions pétrolières à partir de courbes de distillation** (*Petroleum Fractions From Distillation Curves*) à l’étape Constituants (*Compounds*) de l’assistant Nouvelle simulation (*New Simulation*).

Les étapes sont listées sur le côté gauche de l’assistant, et elles dépendent du point de départ. Une fois que vous avez vu une étape, vous pouvez y revenir en cliquant sur son nom, modifier les données et examiner à nouveau les pseudo-composés. La simulation ne change pas tant que vous n’avez pas cliqué sur **Terminer** (*Finish*) à la dernière étape.

#### Point de départ



<a id="fig:fluid-start"></a>
![<span id="fig:fluid-start" data-label="fig:fluid-start"></span>Les points de départ de l’assistant Caractérisation des fluides (<em>Fluid Characterization</em>).](images/screens_fluid/start.png)

*Figure 1: <span id="fig:fluid-start" data-label="fig:fluid-start"></span>Les points de départ de l’assistant Caractérisation des fluides (<em>Fluid Characterization</em>).*



Choisissez ce que vous savez du fluide:

- **Propriétés globales d’une fraction plus** (*Bulk Properties of a Plus Fraction*): la masse molaire, la densité relative ou la température d’ébullition moyenne d’une fraction C7+. L’assistant la divise en pseudo-composés avec des distributions gamma de ces propriétés (Whitson).

- **Courbe de distillation** (*Distillation Curve*): une courbe TBP (ASTM D2892), ASTM D86, D1160, D2887 ou EFV, que l’assistant convertit en courbe TBP et découpe en pseudo-composés.

- **Tableau de pseudo-composés** (*Table of Pseudocomponents*): une ligne par pseudo-composé avec ce que vous en savez. Les corrélations estiment ce que la ligne laisse vide.

- **Analyse enregistrée** (*Saved Assay*): une analyse qu’une caractérisation a enregistrée dans la simulation, ou un fichier d’analyse (.dwasf). Les étapes suivantes affichent ses données, et vous pouvez les modifier avant la caractérisation.

- **Polymère** (*Polymer*): des coupes d’un polymère le long de sa distribution de masse molaire, ou un copolymère de deux unités de répétition.

- **Huile SARA pour les asphaltènes** (*SARA Oil for Asphaltenes*): ce point de départ apparaît lorsque le paquet Asphaltènes (PC-SAFT) est installé, et il est décrit à la fin de cette section.

#### Propriétés globales



<a id="fig:fluid-bulk"></a>
![<span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Les propriétés globales d’une fraction plus.](images/screens_fluid/bulk.png)

*Figure 2: <span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Les propriétés globales d’une fraction plus.*



Indiquez au moins la masse molaire, la densité relative ou la température normale d’ébullition moyenne de la fraction plus. Plus vous en indiquez, meilleure est la division; la densité relative est la plus utile, et les viscosités à deux températures améliorent la viscosité de l’huile. Lorsque vous n’indiquez que la température d’ébullition, l’assistant résout ensemble la masse molaire et la densité relative de chaque coupe.

La distribution commence à la masse molaire, à la densité relative et à la température d’ébullition du composé le plus léger que la fraction plus peut contenir, soit 80, 0.7 et 333 K par défaut, des valeurs qui conviennent à une fraction C7+. L’analyse PNA de la fraction est facultative; lorsque vous l’indiquez, chaque pseudo-composé reçoit les mêmes fractions de paraffines, de naphtènes et d’aromatiques.

#### Courbe de distillation



<a id="fig:fluid-curve"></a>
![<span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Une courbe de distillation collée dans l’assistant.](images/screens_fluid/curve.png)

*Figure 3: <span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Une courbe de distillation collée dans l’assistant.*



Choisissez la courbe et la base de la fraction distillée (volume de liquide, moles ou masse), puis saisissez les points. Vous pouvez aussi les coller avec **Coller depuis le presse-papiers** (*Paste From the Clipboard*), par exemple depuis un tableur, ou les importer depuis un fichier XLSX, CSV ou texte. L’assistant lit les titres des colonnes d’un fichier (Distilled, T, MW, SG, etc., avec l’unité entre parenthèses, comme dans « T (C) »); lorsqu’un fichier n’a pas de titres, il lit les colonnes dans l’ordre du tableau.

La colonne des températures est obligatoire, et les autres colonnes sont facultatives:

- **Masse molaire et SG:** lorsque la courbe les fournit, l’assistant les interpole au milieu de chaque coupe au lieu de les estimer. La colonne SG peut contenir la densité à 20 C (d20).

- **Viscosités 1 et 2:** les viscosités cinématiques aux deux températures indiquées sous le tableau.

- **P, N et A:** l’analyse PNA des points, interpolée au milieu de chaque coupe.

Le K de Watson (*Watson K*) de l’échantillon permet de ramener une courbe D1160 de 10 mmHg à la pression atmosphérique. La masse molaire et la densité API de l’échantillon sont facultatives: lorsque vous les indiquez, l’assistant met à l’échelle les masses molaires et les densités relatives des coupes afin que l’échantillon ait ces valeurs. Une courbe EFV est convertie en D86 puis en TBP, et la conversion nécessite la densité relative de l’échantillon, qui provient de la densité API, de la colonne SG ou, lorsque aucune des deux n’est indiquée, d’une valeur par défaut de 0.85.

#### Fractions légères et contaminants



<a id="fig:fluid-lightends"></a>
![<span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Les fractions légères d’un brut.](images/screens_fluid/lightends.png)

*Figure 4: <span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Les fractions légères d’un brut.*



Une analyse de brut indique ses fractions légères séparément de la courbe de distillation: une courte liste de composés réels, des inertes et du méthane jusqu’aux pentanes, chacun avec sa fraction du brut entier. Elles ne représentent que quelques pour cent, mais elles déterminent le début du flash, de sorte qu’un brut caractérisé à partir de la seule courbe ne produit pas le gaz que produit le brut réel. Ajoutez une ligne par composé, avec son pourcentage dans le fluide entier, et choisissez la base des pourcentages (moles, masse ou volume de liquide). La composition définie d’une fraction plus va dans la même liste.

Lorsque la courbe ne couvre que la matière qui restait après l’élimination des fractions légères, les pseudo-composés sont réduits à la part que les fractions légères leur laissent. Lorsque la courbe a été obtenue sur le brut entier, cochez **La courbe couvre les fractions légères** (*The curve covers the light ends*), afin que les coupes commencent au-dessus d’elles et que la même matière ne soit pas comptée deux fois; les fractions légères doivent alors être exprimées sur la base de la courbe. L’assistant refuse un composé qui bout au-dessus des heptanes, un pseudo-composé ou un composé indiqué deux fois, et il vous avertit lorsqu’un composé se situe entre les pentanes et les heptanes.

Les contaminants du fluide entier sont facultatifs: le soufre, l’azote et le soufre mercaptan, le nickel, le vanadium, le fer et le sodium, le carbone résiduel Conradson, les asphaltènes et l’indice d’acide total. L’assistant les répartit entre les pseudo-composés selon la température d’ébullition, avec plus de soufre et de métaux dans les coupes lourdes et plus de mercaptans dans les coupes légères. Les opérations unitaires de raffinage les lisent, ainsi que l’analyse PNA des pseudo-composés. Un tableau de pseudo-composés accepte aussi les contaminants du fluide entier.

#### Coupes



<a id="fig:fluid-cuts"></a>
![<span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>La courbe TBP ajustée et les coupes.](images/screens_fluid/cuts.png)

*Figure 5: <span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>La courbe TBP ajustée et les coupes.*



L’assistant convertit la courbe en courbe TBP (Riazi pour D86, Daubert pour D2887, Wauquier et Maxwell-Bonnell pour D1160), y ajuste un polynôme et la découpe en un nombre donné de coupes de même intervalle de température ou aux températures que vous indiquez. Chaque coupe devient un pseudo-composé à sa température d’ébullition médiane. Le graphique montre les points convertis, la courbe ajustée et le milieu de chaque coupe.

#### Corrélations

Choisissez les corrélations qui estiment les propriétés des pseudo-composés: la masse molaire (Winn, Riazi, Lee-Kesler ou Farah), la densité relative et la viscosité des coupes lorsque la courbe ne les fournit pas, la température et la pression critiques (Riazi-Daubert, Riazi 2005, Lee-Kesler, Farah, Twu ou la méthode de Riazi pondérée par l’analyse PNA) et le facteur acentrique (Lee-Kesler ou Korsten). Les corrélations déjà choisies conviennent à la plupart des fractions pétrolières. Les corrélations de Farah déduisent le point critique des viscosités des coupes, de sorte qu’elles conviennent aux fractions dont les viscosités ont été mesurées.

L’assistant peut aussi ajuster le facteur acentrique de chaque pseudo-composé afin que le paquet de propriétés de la simulation reproduise sa température d’ébullition, et le paramètre de Rackett afin que le paquet reproduise sa densité relative. Il ajuste toujours la translation de volume des équations de Peng-Robinson et de Soave-Redlich-Kwong sur la densité relative.

#### Tableau de pseudo-composés

Saisissez, collez ou importez une ligne par pseudo-composé: son nom, sa fraction molaire dans le fluide (facultative) et au moins la masse molaire, la température d’ébullition ou la densité relative. La température et la pression critiques, le facteur acentrique et l’analyse PNA sont facultatifs. Les valeurs qu’une ligne fournit sont conservées, et les corrélations estiment les autres. Lorsque les lignes ne fournissent pas de fractions molaires, le courant reçoit des fractions molaires égales.

#### Polymère



<a id="fig:fluid-polymer"></a>
![<span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Les coupes d’un polymère.](images/screens_fluid/polymer.png)

*Figure 6: <span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Les coupes d’un polymère.*



Pour diviser un polymère en coupes, choisissez le polymère de base (un composé dont la formule se termine par n), sa masse molaire moyenne en nombre, sa polydispersité, le nombre de coupes et la distribution (Schulz-Zimm ou log-normale). Les coupes partagent le numéro CAS du polymère de base, de sorte que PC-SAFT réutilise ses paramètres de segment, et seule la masse molaire, et avec elle le nombre de segments, change d’une coupe à l’autre. Les masses molaires moyennes en nombre et en masse des coupes correspondent à celles de la distribution.

Pour construire un copolymère, choisissez les deux unités de répétition, la fraction massique de la seconde, la masse molaire moyenne en nombre du copolymère et la séquence (statistique ou alternée). La simulation nécessite un paquet de propriétés PC-SAFT, et Terminer (*Finish*) transmet à chaque paquet PC-SAFT de la simulation la composition et la séquence du copolymère.

#### Revue



<a id="fig:fluid-review"></a>
![<span id="fig:fluid-review" data-label="fig:fluid-review"></span>Les pseudo-composés d’une courbe de distillation.](images/screens_fluid/review.png)

*Figure 7: <span id="fig:fluid-review" data-label="fig:fluid-review"></span>Les pseudo-composés d’une courbe de distillation.*



L’étape de revue affiche les pseudo-composés avec leurs fractions molaires, températures d’ébullition, densités relatives, masses molaires, points critiques, facteurs acentriques et viscosités, ainsi qu’un graphique des fractions molaires en fonction de la température d’ébullition. Pour une analyse, le contrôle de qualité sous le tableau compare la masse molaire, la densité relative, la densité API, la température d’ébullition et les viscosités de l’analyse avec celles du fluide caractérisé, et il liste les fractions légères. Pour modifier les pseudo-composés, revenez aux données ou aux corrélations.

#### Utiliser le résultat



<a id="fig:fluid-use"></a>
![<span id="fig:fluid-use" data-label="fig:fluid-use"></span>Ce que fait Terminer (<em>Finish</em>) avec les pseudo-composés.](images/screens_fluid/use.png)

*Figure 8: <span id="fig:fluid-use" data-label="fig:fluid-use"></span>Ce que fait Terminer (<em>Finish</em>) avec les pseudo-composés.*



Choisissez ce que fait Terminer avec les pseudo-composés:

- **Ajouter les pseudo-composés à la simulation** (*Add the pseudocomponents to the simulation*): les pseudo-composés et les fractions légères sont ajoutés aux composés de la simulation et à chaque courant de matière.

- **Ajouter un courant de matière avec le fluide** (*Add a material stream with the fluid*): un nouveau courant porte la composition du fluide, à la température, à la pression et au débit massique que vous indiquez, avec les contaminants des pseudo-composés.

- **Enregistrer l’analyse dans la simulation** (*Save the assay in the simulation*): l’analyse conserve les données, les fractions légères et les contaminants, de sorte que vous pouvez repartir d’elle avec **Analyse enregistrée** (*Saved Assay*).

- **Enregistrer l’analyse dans un fichier** (*Save the assay to a file*): un fichier d’analyse (.dwasf) qu’une autre simulation peut ouvrir.

- **Ajouter les pseudo-composés à une base de données de composés (XML)** (*Add the pseudocomponents to a compound database (XML)*): une base de données utilisateur que les paramètres des composés peuvent charger.

Les pseudo-composés ne sont disponibles que dans la simulation à laquelle ils ont été ajoutés, sauf si vous les ajoutez à une base de données de composés.

#### Huile SARA pour les asphaltènes



<a id="fig:fluid-sara"></a>
![<span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>L’huile SARA du paquet Asphaltènes (PC-SAFT).](images/screens_fluid/sara.png)

*Figure 9: <span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>L’huile SARA du paquet Asphaltènes (PC-SAFT).*



Avec le paquet Asphaltènes (PC-SAFT) (Patreon, Premium+), l’assistant caractérise une huile à partir de la composition de son gaz et de l’analyse SARA de son huile de stockage, comme le décrit le chapitre du paquet. Les composés légers proviennent de la liste des composés de la simulation, donc ajoutez-les d’abord à cette liste. Indiquez la composition du gaz du fluide vivant, ou celle du gaz du séparateur avec le rapport gaz/huile, les saturés, aromatiques, résines et asphaltènes de l’huile de stockage, sa masse molaire et, de façon facultative, sa masse volumique, ainsi que les données de l’asphaltène. La deuxième étape affiche les pseudo-composés et leurs paramètres PC-SAFT. Terminer (*Finish*) les ajoute à la simulation, ajoute le paquet Asphaltènes (PC-SAFT) lorsque la simulation ne l’a pas, et ajoute le courant d’huile vivante lorsque vous indiquez son nom. Vous pouvez aussi partir d’un fichier de cas d’asphaltènes (.dwasph).

