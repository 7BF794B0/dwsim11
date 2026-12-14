# Créateur de composés

Le Créateur de composés (*Compound Creator*) crée les composés que les banques de données n’ont pas: une molécule à partir de sa structure ou des propriétés que vous connaissez, un composé importé d’une source, une copie d’un composé des banques de données que vous modifiez, un solide, une biomasse ou une huile Black Oil. C’est un assistant, identique dans l’interface classique et dans l’interface multiplateforme, et il remplace le Créateur de composés, la fenêtre de création d’un nouveau solide (*Create New Solid*), les créateurs de composés de biomasse et Black Oil et les fenêtres d’importation de composés des versions précédentes.

Ouvrez-le de l’une des façons suivantes:

- avec la carte **Constituants et données** (*Compounds and Data*) de l’écran d’accueil;

- avec **Fichier \> Nouvelle étude du créateur de composés** (*File \> New Compound Creator Study*), **Fichier \> Assistant de création de composés** (*File \> Compound Creator Wizard*) ou **Outils \> Assistant de création de composés** (*Tools \> Compound Creator Wizard*) d’une simulation dans l’interface classique, et avec **Outils \> Créer un composé** (*Tools \> Create Compound*) d’une simulation dans l’interface multiplateforme;

- avec les boutons d’importation de composés des paramètres de la simulation (Thermo et Chemicals (*Thermo and Chemicals*), sources en ligne, base de données locale ThermoData), qui l’ouvrent sur cette source, et avec les éléments de **Ajouter depuis d’autres sources** (*Add From Other Sources*) à l’étape Constituants (*Compounds*) de l’assistant Nouvelle simulation (*New Simulation*);

- en ouvrant un fichier d’étude (.dwcsd2, ou les fichiers binaires .dwcsd des versions précédentes), ou un fichier de composé (.json) avec **Fichier \> Ouvrir** (*File \> Open*).

Les étapes sont listées sur le côté gauche de l’assistant, et elles dépendent du type de composé. Une fois que vous avez vu une étape, vous pouvez y revenir en cliquant sur son nom. Rien ne change en dehors de l’assistant tant que vous ne cliquez pas sur **Terminer** (*Finish*) à la dernière étape. Lorsque l’assistant s’ouvre sur une simulation, Terminer peut y ajouter le composé.

#### Point de départ



<a id="fig:compound-start"></a>
![<span id="fig:compound-start" data-label="fig:compound-start"></span>Le point de départ du Créateur de composés (<em>Compound Creator</em>).](images/screens_compound/step1.png)

*Figure 1: <span id="fig:compound-start" data-label="fig:compound-start"></span>Le point de départ du Créateur de composés (<em>Compound Creator</em>).*



Choisissez ce que vous savez du composé:

- **À partir de la structure (*From the Structure*):** saisissez le SMILES de la molécule ou comptez ses groupes. Le créateur estime les constantes et les propriétés à partir des groupes.

- **À partir des propriétés connues (*From Known Properties*):** saisissez la masse molaire, le point d’ébullition, le point critique et tout ce que vous connaissez d’autre, et le créateur estime le reste.

- **Importer depuis une source (*Import from a Source*):** recherchez dans la base de données locale de composés purs, dans Cheméo ou dans les bibliothèques Thermo et Chemicals (*Thermo and Chemicals*), ou lisez un composé depuis un fichier JSON.

- **Copier un composé de la banque de données (*Copy a Databank Compound*):** partez d’un composé des banques de données et modifiez ce dont vous avez besoin, par exemple son nom ou l’une de ses équations.

- **Un solide** (*A Solid*), **Une biomasse** (*A Biomass*) et **Une huile Black Oil (*A Black Oil*):** les types de composés qui ont leur propre étape, décrite ci-dessous.

- **Ouvrir une étude enregistrée (*Open a Saved Study*):** poursuivez un composé que vous avez enregistré comme étude.

#### Source



<a id="fig:compound-source"></a>
![<span id="fig:compound-source" data-label="fig:compound-source"></span>La recherche dans une source.](images/screens_compound/source.png)

*Figure 2: <span id="fig:compound-source" data-label="fig:compound-source"></span>La recherche dans une source.*



Cette étape apparaît lorsque vous importez un composé ou que vous en copiez un. Pour importer, choisissez la source, saisissez un nom, un numéro CAS ou une formule, puis cliquez sur **Rechercher** (*Search*). Choisissez ensuite le composé dans les résultats et cliquez sur **Importer le composé sélectionné** (*Import the Selected Compound*). Pour lire un fichier JSON, choisissez **Fichier JSON** (*JSON file*) comme source et sélectionnez le fichier. Pour copier un composé des banques de données, choisissez-le dans la liste, dans laquelle vous pouvez rechercher par nom, numéro CAS ou formule.

La base de données locale de composés purs (ThermoData) est un cache hors ligne des données expérimentales de composés purs de la NIST ThermoML Archive. La première fois que vous l’utilisez, téléchargez-la avec **Télécharger la base de données** (*Download the Database*). Pour le composé que vous choisissez, le créateur prend le meilleur enregistrement de chaque propriété (un ajustement que fournit la source, puis l’enregistrement qui a le plus de points, puis la publication la plus récente), ajuste une équation de pression de vapeur DIPPR-101 aux points lorsqu’il y en a assez, et prend le SMILES dans PubChem lorsque l’enregistrement n’en a pas.

Les valeurs que fournit une source sont conservées telles quelles, et le créateur estime les autres dans les étapes suivantes. Si une source conserve les coefficients de ses équations dans ses propres unités (ChemSep ou KDB, dont la masse volumique du liquide est en kmol/m3), ils sont convertis dans les unités d’un composé utilisateur, et le créateur vous avertit lorsqu’il ne peut pas déterminer les unités d’une source.

#### Identification

Saisissez le nom du composé et, si vous les avez, son numéro CAS, sa formule et un commentaire. La simulation et les paquets de propriétés connaissent le composé par son nom, donc le nom doit être différent de ceux des composés des banques de données. Lorsque le composé a des groupes, le créateur en déduit la formule.

#### Structure



<a id="fig:compound-structure"></a>
![<span id="fig:compound-structure" data-label="fig:compound-structure"></span>Les groupes de la structure de la molécule.](images/screens_compound/step3.png)

*Figure 3: <span id="fig:compound-structure" data-label="fig:compound-structure"></span>Les groupes de la structure de la molécule.*



Les groupes de la molécule donnent les estimations des constantes et les paramètres des modèles UNIFAC. Saisissez le SMILES de la molécule et cliquez sur **Trouver les groupes dans le SMILES** (*Find the Groups in the SMILES*): le créateur décompose la molécule en groupes UNIFAC, en groupes des deux modèles UNIFAC modifiés (Dortmund et NIST) et en groupes de Joback, et indique lesquels de ces modèles couvrent toute la molécule. **Obtenir les groupes depuis la DDB** (*Get the Groups from the DDB*) lit les groupes UNIFAC et UNIFAC modifié du composé dans la Dortmund Data Bank à partir de son numéro CAS, par Internet.

Les tableaux des groupes montrent le nombre de chaque groupe, et vous pouvez les modifier ou saisir les groupes d’une molécule sans SMILES. Choisissez le tableau dans la liste **Groupes** (*Groups*), et cochez **Afficher uniquement les groupes de la molécule** (*Show only the groups of the molecule*) pour masquer les autres. Le tableau Joback montre les groupes qui viennent de la structure, et vous pouvez y ajouter des groupes. Le dernier tableau ajoute les atomes que les groupes n’ont pas.

Lorsque la molécule a un SMILES, les groupes de Joback en sont tirés, parce que le SMILES distingue les carbones de cycle; sinon, ils viennent des groupes UNIFAC, comme dans les versions précédentes. La méthode de Joback couvre le carbone, l’hydrogène, l’oxygène, l’azote, le soufre et les halogènes. Avec d’autres atomes, le créateur n’estime pas les constantes à partir des groupes, sauf si vous cochez **Estimer les constantes même lorsque la méthode de Joback ne couvre pas tous les atomes** (*Estimate the constants even when the Joback method doesn’t cover every atom*).

#### Constantes



<a id="fig:compound-constants"></a>
![<span id="fig:compound-constants" data-label="fig:compound-constants"></span>Les constantes du composé.](images/screens_compound/step4.png)

*Figure 4: <span id="fig:compound-constants" data-label="fig:compound-constants"></span>Les constantes du composé.*



Le tableau liste les constantes du composé, dans les unités de température et de pression que vous choisissez au-dessus. Si la case **Estimer** (*Estimate*) est cochée, le créateur estime la valeur. Lorsque vous saisissez une valeur, la case est décochée, la valeur est conservée, et les estimations qui en dépendent l’utilisent. La colonne **Origine** (*Origin*) indique si une valeur a été estimée, saisie ou importée (avec le nom de la source).

Les estimations sont celles de la méthode de Joback pour le point d’ébullition, la température, la pression et la compressibilité critiques, le point de fusion, l’enthalpie de fusion ainsi que les enthalpies et les énergies de Gibbs de formation. Le facteur acentrique est calculé à partir du point d’ébullition et du point critique avec la corrélation de Lee-Kesler, et les paramètres de Chao-Seader sont calculés à partir des mêmes valeurs. Les paramètres de volume et de surface UNIQUAC sont les sommes de ceux des groupes UNIFAC. **Estimer à nouveau toutes les valeurs** (*Estimate Every Value Again*) coche toutes les cases et estime toutes les valeurs à partir des groupes.

#### Propriétés dépendant de la température



<a id="fig:compound-tdep"></a>
![<span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Une équation de pression de vapeur ajustée à des points mesurés.](images/screens_compound/step5.png)

*Figure 5: <span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Une équation de pression de vapeur ajustée à des points mesurés.*



Choisissez une propriété dans la liste: la pression de vapeur, les capacités calorifiques du gaz parfait et du liquide, la masse volumique, la viscosité et la conductivité thermique du liquide, et la masse volumique et la capacité calorifique du solide. Pour chacune, choisissez la source des valeurs:

- **Estimer (*Estimate*):** le moteur estime la propriété (Lee-Kesler pour la pression de vapeur, Rackett pour la masse volumique du liquide, Rowlinson-Bondi pour la capacité calorifique du liquide), et le créateur estime la capacité calorifique du gaz parfait à partir des groupes de Joback et la masse volumique du solide à partir de la masse volumique du liquide au point de fusion.

- **Saisir les coefficients (*Type the coefficients*):** choisissez l’une des équations de DWSIM, ou écrivez une expression de T, et saisissez les coefficients A à E. L’équation renvoie la propriété dans les unités d’un composé utilisateur (Pa, J/(kmol.K), kg/m3 pour la masse volumique du liquide, kmol/m3 pour la masse volumique du solide, Pa.s, W/(m.K)).

- **Ajuster aux points (*Fit to points*):** saisissez ou collez les points mesurés, ou importez-les depuis un tableur ou un fichier texte, et cliquez sur **Ajuster l’équation** (*Fit the Equation*). Le créateur ajuste l’équation de DWSIM qui convient à la propriété (101 pour la pression de vapeur et la viscosité du liquide, 105 pour la masse volumique du liquide et un polynôme pour les autres) et affiche l’écart moyen par rapport aux points.

Le graphique montre la courbe de la propriété et, pour un ajustement, les points mesurés.

#### Solide, biomasse et Black Oil



<a id="fig:compound-blackoil"></a>
![<span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Les données d’une huile Black Oil.](images/screens_compound/blackoil.png)

*Figure 6: <span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Les données d’une huile Black Oil.*



Ces trois types de composés ont leur propre étape à la place de la structure, des constantes et des propriétés dépendant de la température:

- **Solide (*Solid*):** la masse molaire, la masse volumique, la capacité calorifique ainsi que l’enthalpie et l’énergie de Gibbs de formation. Le composé a un point de fusion, un point d’ébullition et un point critique très au-dessus de toute température de procédé, de sorte qu’il ne fond pas et ne se vaporise pas dans un procédé.

- **Biomasse (*Biomass*):** la formule élémentaire (C, H, O, N et S), le type de biomasse, les C-moles par mole et les valeurs cinétiques par défaut dont partent les bioréacteurs. L’étape affiche la masse molaire, le degré de réduction et l’enthalpie de formation qui découlent de la formule.

- **Black Oil:** la densité API de l’huile, la densité relative du gaz, le rapport gaz-huile, la teneur en eau, deux points facultatifs de la viscosité de l’huile, et les points PVT de laboratoire qui étalonnent les corrélations du paquet de propriétés Black Oil. **Étalonner avec les données de laboratoire** (*Calibrate With the Lab Data*) ajuste les multiplicateurs de Rs, de Bo, du point de bulle et de la viscosité de l’huile.

#### Revue



<a id="fig:compound-review"></a>
![<span id="fig:compound-review" data-label="fig:compound-review"></span>La revue du composé.](images/screens_compound/step6.png)

*Figure 7: <span id="fig:compound-review" data-label="fig:compound-review"></span>La revue du composé.*



La revue affiche les principales valeurs du composé et la provenance de chaque propriété dépendant de la température, et liste les vérifications du composé: une masse molaire qui ne correspond pas à la formule, un point critique qui semble copié d’un autre composé, une capacité calorifique manquante, un ajustement qui n’a pas abouti, etc. Les vérifications ne vous empêchent pas de continuer. Pour comparer le composé avec un composé des banques de données, choisissez-en un dans la liste: le graphique montre les courbes des deux, pour la propriété que montre l’étape précédente.

#### Utiliser le composé



<a id="fig:compound-use"></a>
![<span id="fig:compound-use" data-label="fig:compound-use"></span>Ce que Terminer (<em>Finish</em>) fait du composé.](images/screens_compound/step7.png)

*Figure 8: <span id="fig:compound-use" data-label="fig:compound-use"></span>Ce que Terminer (<em>Finish</em>) fait du composé.*



Choisissez ce que Terminer fait du composé:

- **Ajouter le composé à la simulation (*Add the compound to the simulation*):** le composé rejoint les composés de la simulation sur laquelle l’assistant s’est ouvert, ainsi que chaque courant de matière. Si la simulation a un composé de ce nom, ses valeurs sont remplacées, et les courants le conservent.

- **Enregistrer le composé dans un fichier JSON (*Save the compound as a JSON file*):** toute simulation peut charger le fichier dans les paramètres des composés.

- **Ajouter le composé à une base de données utilisateur (XML) (*Add the compound to a user database (XML)*):** si le fichier contient un composé du même nom, il est remplacé.

- **Conserver le composé pour les prochaines sessions (*Keep the compound for the next sessions*):** DWSIM charge le composé avec les banques de données à chaque démarrage, depuis le dossier addcomps.

- **Enregistrer l’étude (*Save the study*):** l’étude conserve les groupes, les points et les choix du créateur, de sorte que vous pouvez la rouvrir et modifier le composé.

Une biomasse et une huile Black Oil sont conservées par défaut pour les prochaines sessions. Dans les versions précédentes, DWSIM devait redémarrer avant de pouvoir les utiliser; désormais, Terminer les ajoute aussi à la simulation ouverte.

