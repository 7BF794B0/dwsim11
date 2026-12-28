# Régression de données

L’assistant Régression de données ajuste les paramètres d’interaction binaire d’un paquet de propriétés à des données mesurées d’équilibre de phases d’un couple de constituants. Ouvrez-le avec **Fichier \> Nouvelle étude de régression de données** (*File \> New Data Regression Study*) ou avec la carte **Régression de données** (*Data Regression*) de l’écran d’accueil dans l’interface classique, et avec **Outils \> Régression de données** (*Tools \> Data Regression*) dans l’interface multiplateforme. Il s’ouvre aussi lorsque vous ouvrez un fichier de cas de régression (.dwrsd), et depuis les paramètres d’interaction d’un paquet de propriétés NRTL ou UNIQUAC : avec le bouton **Régression** (*Regress*) à côté d’un couple dans l’interface multiplateforme, et avec **Regress this binary** dans le menu contextuel d’un couple dans l’interface classique.

L’assistant ajuste les paramètres des modèles suivants :

- NRTL (A12 et A21 en cal/mol et le facteur de non-aléatoirité alpha12), UNIQUAC et Wilson (A12 et A21 en cal/mol) ;

- Peng-Robinson, Soave-Redlich-Kwong et Lee-Kesler-Plöcker (kij) ;

- Peng-Robinson-Stryjek-Vera 2 dans les formes de Margules (PRSV2-M) et de van Laar (PRSV2-VL) (kij et kji).

Il accepte les types de données suivants :

- équilibre liquide-vapeur à pression constante (T-x-y), à température constante (P-x-y), ou avec T et P mesurées à chaque point (T-P-x-y) ;

- équilibre liquide-liquide à pression constante (T-x-x), à température constante (P-x-x), ou avec T et P mesurées à chaque point (T-P-x-x) ;

- équilibre solide-liquide des mélanges à eutectique et des solutions solides (températures du liquidus et du solidus).

L’assistant comporte huit étapes, listées sur son côté gauche. Une fois que vous avez vu une étape, vous pouvez y revenir en cliquant sur son nom. Rien ne change en dehors de l’assistant tant que vous ne cliquez pas sur **Terminer** (*Finish*) à la dernière étape, de sorte que vous pouvez exécuter la régression, examiner les résultats, revenir aux données ou au modèle et l’exécuter de nouveau autant de fois que nécessaire.

#### Point de départ



<a id="fig:regression-start"></a>
![<span id="fig:regression-start" data-label="fig:regression-start"></span>Le point de départ de l’assistant Régression de données (<em>Data Regression</em>).](images/screens_regression/step1.png)

*Figure 1: <span id="fig:regression-start" data-label="fig:regression-start"></span>Le point de départ de l’assistant Régression de données (<em>Data Regression</em>).*



Choisissez **Nouvelle régression** (*New Regression*) pour partir d’un tableau vide, **Ouvrir un cas enregistré** (*Open a Saved Case*) pour poursuivre une régression que vous avez enregistrée auparavant, ou **Ouvrir un exemple** (*Open an Example*) pour charger l’un des exemples fournis avec DWSIM. Les exemples couvrent des données ELV, ELL et ESL avec des modèles d’activité et des équations d’état.

L’assistant enregistre les cas sous forme de fichiers texte au format JSON avec l’extension .dwrsd. Il ouvre aussi les fichiers binaires .dwrsd de DWSIM 2 à 10 et les fichiers .dwrsd2 des versions antérieures de DWSIM 11.

#### Constituants



<a id="fig:regression-compounds"></a>
![<span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Les constituants des données et le type d’équilibre.](images/screens_regression/step2.png)

*Figure 2: <span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Les constituants des données et le type d’équilibre.*



Saisissez un titre pour la régression, puis choisissez le premier et le second constituant dans les deux listes. Vous pouvez chercher dans une liste par nom, par numéro CAS ou par formule. Les fractions molaires des données (x1 et y1) sont celles du premier constituant, et A12 est le paramètre du premier constituant dans le second.

Choisissez ensuite le type d’équilibre (ELV, ELL, ESL ou solution solide) et ce que les données maintiennent constant : la pression, la température, ou aucune des deux lorsque les deux sont mesurées à chaque point.

#### Données expérimentales



<a id="fig:regression-data"></a>
![<span id="fig:regression-data" data-label="fig:regression-data"></span>Les données expérimentales de la régression.](images/screens_regression/step3.png)

*Figure 3: <span id="fig:regression-data" data-label="fig:regression-data"></span>Les données expérimentales de la régression.*



Lorsque les données maintiennent la pression ou la température constante, saisissez-la dans le champ du haut, dans n’importe quelle unité. Le tableau comporte une ligne par point et une colonne par valeur mesurée. Choisissez les unités des températures et des pressions du tableau dans les listes situées au-dessus de celui-ci. Si vous décochez un point dans la colonne **Utiliser** (*Use*), la régression l’écarte, et le point reste dans le tableau.

Il existe cinq façons de remplir le tableau :

- **Saisir les points :** cliquez sur **Ajouter une ligne** (*Add Row*) et saisissez les valeurs de chaque point.

- **Coller depuis un tableur :** copiez un bloc de cellules dans un tableur, cliquez sur la première cellule du tableau et appuyez sur Ctrl+V. Le bloc remplit le tableau à partir de cette cellule, et le tableau reçoit de nouvelles lignes lorsque le bloc dépasse la dernière. **Coller depuis le presse-papiers** (*Paste From the Clipboard*) fait de même avec le tableau entier.

- **Importer un fichier :** choisissez un classeur XLSX (l’assistant lit sa première feuille) ou un fichier CSV, TSV ou TXT dans **Importer les points depuis un fichier** (*Import the points from a file*). Lorsque la première ligne contient des titres tels que T, P, x1, y1 (x1 et x2 pour l’ELL, x1, T liquidus (*Liquidus T*) et T solidus (*Solidus T*) pour l’ESL, T, g1 et g2 pour les coefficients d’activité à dilution infinie), l’assistant place chaque colonne d’après son titre, et il lit l’unité d’un titre tel que `T (K)` ou `P / kPa`. Lorsque le fichier n’a pas de titres, les colonnes suivent l’ordre du tableau. Si **Une importation remplace les points du tableau** (*An import replaces the points of the table*) est cochée, l’importation prend la place des points que contenait le tableau.

- **Rechercher dans la KDB** (*Search the KDB*) : télécharge les données ELV du couple depuis la Korean Thermophysical Properties Data Bank.

- **Rechercher dans la base de données locale** (*Search the Local Database*) : effectue une recherche dans la base de données locale d’équilibres de phases, que décrit la section [Recherche de données d’équilibre de phases binaires](#sub:regression-thermoml).

Lorsqu’un point ELV a une composition et une température ou une pression, **Calculer les valeurs manquantes** (*Calculate the Missing Values*) calcule les valeurs vides du point (T, P, x1 ou y1) avec un modèle et les paramètres de sa banque de données : le point de bulle à partir d’une composition liquide, ou le point de rosée à partir d’une composition vapeur.

Sous le tableau, l’assistant vérifie les données au fur et à mesure de la saisie : il signale les fractions molaires hors de l’intervalle 0 à 1, les valeurs vides dont les données ont besoin, les points qui répètent un point précédent, et un tableau qui contient moins de points que le modèle n’a de paramètres. Le graphique affiche les points.

Pour les données T-x-y et P-x-y, l’assistant effectue aussi le test des aires de Herington. Il calcule les coefficients d’activité à partir des données avec une vapeur idéale et les pressions de vapeur des constituants, et il compare les aires de $\ln(\gamma_{1}/\gamma_{2})$ au-dessus et au-dessous de zéro en fonction de $x_{1}$ . D est l’aire nette rapportée à l’aire totale, en pourcentage. Les données isobares réussissent le test lorsque $D-J<10$ , où $J=150\,(T_{max}-T_{min})/T_{min}$ , et les données isothermes le réussissent lorsque $D<10$ . Les données couvrent rarement x1 de 0 à 1, donc considérez le test comme une indication. Si les données échouent au test, vérifiez les compositions de la vapeur, ou ajustez uniquement les températures ou les pressions.

La régression peut ajuster plusieurs tableaux à la fois. **Ajouter un jeu de données** (*Add a Data Set*) ajoute un tableau d’un autre type : ELV T-x-y, P-x-y ou T-P-x-y, ELL, coefficients d’activité à dilution infinie, ou azéotropes. Chaque jeu a son propre tableau, sa propre température ou pression constante et sa propre pondération, et **Jeu de données dans le tableau** (*Data set in the table*) choisit le jeu que le tableau affiche. **Supprimer ce jeu de données** (*Remove This Data Set*) supprime le jeu affiché dans le tableau. Les données principales, dont le type est choisi à l’étape Constituants (*Compounds*), restent toujours.

- **Coefficients d’activité à dilution infinie** (*Activity coefficients at infinite dilution*) **:** chaque point contient la température et le coefficient d’activité à dilution infinie du premier constituant dans le second (g1), du second dans le premier (g2), ou les deux. Le modèle les calcule à une fraction molaire de 1E-8, et ils nécessitent un modèle d’activité (NRTL, UNIQUAC ou Wilson).

- **Azéotropes** (*Azeotropes*) **:** chaque point contient la température, la pression et la fraction molaire du premier constituant dans l’azéotrope. Le modèle calcule le point de bulle de ce liquide à cette pression, et la régression compare la température de bulle avec la température mesurée et la composition de la vapeur avec celle du liquide, puisque les deux sont identiques à un azéotrope.

Avec plusieurs jeux de données, la fonction objectif additionne, pour chaque jeu, la moyenne des carrés des écarts multipliée par sa pondération. Afin que des jeux de types différents puissent être additionnés, les écarts de température et de pression sont divisés par les valeurs mesurées, ceux des fractions molaires sont pris tels quels, et ceux des coefficients d’activité sont pris sur une échelle logarithmique, le tout en pourcentage. Une pondération de 0 exclut un jeu de l’ajustement, et les résultats montrent quand même comment le modèle le prédit.

#### Modèle



<a id="fig:regression-model"></a>
![<span id="fig:regression-model" data-label="fig:regression-model"></span>Le modèle et ses paramètres.](images/screens_regression/step4.png)

*Figure 4: <span id="fig:regression-model" data-label="fig:regression-model"></span>Le modèle et ses paramètres.*



L’assistant recommande jusqu’à trois modèles pour les constituants et les données : des modèles d’activité (NRTL, UNIQUAC, Wilson) pour l’ELV de constituants polaires à basse pression, pour l’ELL et pour l’ESL, et des équations d’état pour les hydrocarbures, les gaz et les pressions supérieures à 10 bar. Lee-Kesler-Plöcker passe en premier lorsqu’un gaz léger tel que l’hydrogène rencontre un constituant plus lourd. Vous pouvez choisir n’importe quel autre modèle de la liste. Le modèle de Wilson ne peut pas décrire deux phases liquides, c’est pourquoi l’assistant ne le propose pas pour les données ELL.

Le tableau des paramètres contient la valeur initiale et les limites de chaque paramètre. Cochez **Fixe** (*Fixed*) pour maintenir un paramètre à sa valeur initiale, par exemple alpha12 de NRTL à 0.3. Une bonne valeur initiale est importante, parce que deux jeux de paramètres différents peuvent décrire quelques points aussi bien l’un que l’autre. Les boutons sous le tableau vous y aident :

- **Estimer avec UNIFAC** (*Estimate With UNIFAC*) et **Estimer avec Modified UNIFAC (Dortmund)** (*Estimate With Modified UNIFAC (Dortmund)*) : ajustent les paramètres du modèle d’activité aux coefficients d’activité que prédit UNIFAC à partir de la structure des constituants.

- **Utiliser les valeurs de la banque de données** (*Use the Databank Values*) : reprend les paramètres que la banque de données de DWSIM contient pour le couple, lorsqu’elle en contient.

- **Réinitialiser les paramètres** (*Reset the Parameters*) : revient aux valeurs par défaut et aux limites du modèle.

Si **Vapeur idéale** (*Ideal vapor*) est cochée, les coefficients de fugacité de la vapeur valent 1 et toute la non-idéalité se trouve dans le liquide ; si elle est décochée, Peng-Robinson calcule la vapeur. Utilisez les paramètres dans la simulation avec le même choix. Pour UNIQUAC et NRTL et des données à plus d’une température, **Dépendance de A12 et A21 à la température** (*Temperature dependence of A12 and A21*) ajuste A12 et A21 sous la forme $A+B\,T$ ou $A+B\,T+C\,T^{2}$ , avec T en K, à tous les points de tous les jeux de données à la fois, et alpha12 reste constant. Lorsque les données forment un seul tableau, l’assistant ajuste d’abord les paramètres à chaque température et fait passer une droite ou une parabole par ces valeurs, et l’ajustement de tous les points part de là. Lorsqu’il y a plusieurs jeux de données, l’ajustement de $A+B\,T+C\,T^{2}$ part de celui de $A+B\,T$ . Le résultat contient A, B et C des deux paramètres. Si des paramètres ajustés à des coefficients d’activité à dilution infinie prédisent deux liquides là où les données n’en ont pas, un alpha12 libre peut aider.

#### Options de la régression



<a id="fig:regression-options"></a>
![<span id="fig:regression-options" data-label="fig:regression-options"></span>Les options de la régression.](images/screens_regression/step5.png)

*Figure 5: <span id="fig:regression-options" data-label="fig:regression-options"></span>Les options de la régression.*



La régression minimise la somme des carrés des écarts entre les valeurs que calcule le modèle et les valeurs mesurées. Pour les données ELV, elle peut minimiser les écarts de la température ou de la pression de bulle et de la fraction molaire de la vapeur (recommandé), de la température ou de la pression uniquement, ou de la composition de la vapeur uniquement. Pour les données ELL, elle minimise les écarts des compositions des deux liquides, et pour les données ESL, ceux des températures de liquidus et de solidus. Si **Écarts relatifs** (*Relative deviations*) est cochée, chaque écart est divisé par la valeur mesurée, de sorte que les petites valeurs pèsent autant que les grandes. Avec plusieurs jeux de données, l’assistant n’affiche pas **Écarts relatifs**, parce que les écarts de température et de pression sont alors toujours relatifs.

Les valeurs par défaut conviennent à la plupart des données : IPOPT comme optimiseur, une tolérance de 1E-5 et 250 itérations. Si IPOPT ne s’éloigne pas des valeurs initiales, l’assistant poursuit avec Limited Memory BFGS à partir de celles-ci et l’indique dans les résultats. La liste des optimiseurs comprend aussi Truncated Newton, Nelder-Mead Simplex Downhill et les méthodes stochastiques de la bibliothèque SwarmOps.

#### Exécution



<a id="fig:regression-run"></a>
![<span id="fig:regression-run" data-label="fig:regression-run"></span>L’exécution de la régression, avec la fonction objectif à chaque évaluation.](images/screens_regression/step6.png)

*Figure 6: <span id="fig:regression-run" data-label="fig:regression-run"></span>L’exécution de la régression, avec la fonction objectif à chaque évaluation.*



Cliquez sur **Exécuter la régression** (*Run the Regression*). Pendant l’exécution, le graphique suit la fonction objectif à chaque évaluation et la meilleure valeur obtenue jusque-là, et le journal liste les paramètres de chaque évaluation. Vous pouvez cliquer sur **Annuler** (*Cancel*) à tout moment ; l’assistant conserve les meilleurs paramètres trouvés jusqu’alors. **Calculer avec les valeurs initiales** (*Calculate With the Initial Values*) calcule les points une seule fois avec les valeurs initiales, sans l’optimiseur, afin que vous puissiez voir à quelle distance des données le modèle démarre.

Si vous modifiez les données, le modèle ou les options après une exécution, l’assistant vous demande d’exécuter de nouveau la régression avant de continuer.

#### Résultats



<a id="fig:regression-results"></a>
![<span id="fig:regression-results" data-label="fig:regression-results"></span>Les résultats : les paramètres, les écarts et le diagramme de phases.](images/screens_regression/step7.png)

*Figure 7: <span id="fig:regression-results" data-label="fig:regression-results"></span>Les résultats : les paramètres, les écarts et le diagramme de phases.*



Le résumé liste les paramètres et, pour chaque grandeur mesurée, l’écart absolu moyen (AAD), l’écart relatif absolu moyen (AARD, en pourcentage, avec les températures en K) et le plus grand écart avec son point. Il avertit aussi lorsqu’un paramètre a abouti sur l’une de ses limites, lorsque l’optimiseur a utilisé toutes ses itérations, lorsque le modèle n’a pas pu calculer certains points, et lorsqu’un écart est important.

Avec plusieurs jeux de données, le résumé liste les écarts de chaque jeu, et **Jeu de données** (*Data set*) choisit le jeu que le graphique et le tableau affichent. Pour les coefficients d’activité à dilution infinie, le graphique les affiche en fonction de la température. Pour les azéotropes, il affiche les températures mesurées et les températures de bulle que le modèle calcule à la composition et à la pression de chaque azéotrope.

Le graphique affiche le diagramme de phases avec les points mesurés et les courbes du modèle, les valeurs que calcule le modèle en fonction des valeurs mesurées, ou l’écart relatif de chaque point. Pour les données T-x-y, P-x-y et ESL, les courbes du diagramme de phases couvrent toute la plage de composition. Le tableau sous le graphique liste les valeurs mesurées et calculées de chaque point.

Pour améliorer l’ajustement, revenez aux données, au modèle ou aux options avec les étapes de gauche, puis exécutez de nouveau la régression. **Utiliser ces valeurs comme valeurs initiales** (*Use These Values as the Initial Values*) fait partir l’exécution suivante des paramètres trouvés.

#### Utiliser les résultats



<a id="fig:regression-use"></a>
![<span id="fig:regression-use" data-label="fig:regression-use"></span>Ce que fait Terminer (<em>Finish</em>) avec les paramètres.](images/screens_regression/step8.png)

*Figure 8: <span id="fig:regression-use" data-label="fig:regression-use"></span>Ce que fait Terminer (<em>Finish</em>) avec les paramètres.*



Cochez ce que fait **Terminer** avec les paramètres :

- **Écrire les paramètres dans un paquet de propriétés du schéma de procédé** (*Write the parameters into a property package of the flowsheet*) : cette option apparaît lorsqu’une simulation est ouverte et contient un paquet du modèle. L’assistant écrit uniquement les paramètres du couple, et les autres couples conservent leurs valeurs. Résolvez de nouveau le schéma de procédé pour les utiliser.

- **Enregistrer le cas de régression** (*Save the regression case*) : enregistre les constituants, les données, le modèle, les options et le journal dans un fichier .dwrsd.

- **Ajouter les paramètres à une base de données de paramètres d’interaction (XML)** (*Add the parameters to an interaction parameter database (XML)*) : un paquet de propriétés peut charger les paramètres de ce fichier dans son éditeur. Lorsque le fichier contient déjà des paramètres du même couple et du même modèle, les nouveaux les remplacent.

- **Exporter le tableau des points (CSV)** (*Export the table of points (CSV)*) : enregistre les valeurs mesurées et calculées de chaque point.

Lorsque l’éditeur d’un paquet de propriétés a ouvert l’assistant pour un couple, l’assistant démarre sur les constituants de ce couple et sur ce modèle, et Terminer renvoie les paramètres à l’éditeur.

#### Recherche de données d’équilibre de phases binaires {#sub:regression-thermoml}

Le bouton **Rechercher dans la base de données locale** (*Search the Local Database*) de l’étape Données expérimentales (*Experimental Data*) recherche des jeux de données d’équilibre de phases binaires dans une copie hors ligne de l’archive NIST ThermoML. La première recherche propose de télécharger la base de données (environ 94 MB, 800 MB une fois installée), qui est placée dans `%LOCALAPPDATA%/DWSIM/PhaseEquilibrium` ; les recherches se font ensuite hors ligne.

La recherche trouve les jeux de données du couple, filtrés selon le type d’équilibre de l’assistant, et les liste par nombre de points, avec le type d’équilibre, les plages de T et de P, la méthode de mesure et la référence (auteurs, revue, année et DOI). Lorsque vous choisissez un jeu de données, ses points sont placés dans le tableau : température, pression et fractions molaires du liquide, ainsi que les fractions molaires de la vapeur pour les données ELV.

