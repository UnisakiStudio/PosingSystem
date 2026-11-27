# Unisaki Posing System 3.2.1 — Guide en français

Unisaki Posing System est le système commun de Kawaii Posing, Cool Posing et des outils associés.
Installez ensemble le produit acheté et ce système avec VCC ou ALCOM. Utilisez Unity 2022.3,
VRChat Avatars SDK 3.10.4+, Modular Avatar 1.16.2+ et NDMF 1.14.8+.

## Langue

Choisissez **Language / 言語** en haut de l’Inspector de l’outil. Un même choix détermine la langue
de l’Inspector et du menu VRChat généré. Renvoyez l’avatar après avoir changé sa langue.
Votre dernier choix est mémorisé pour les autres projets du même utilisateur du système sur cet
ordinateur. Sans choix enregistré, l’outil suit la langue du système et utilise l’anglais si nécessaire.
Tous les outils de poses et avatars utilisent la même langue. La modifier dans l’Inspector de n’importe quel outil met à jour le réglage commun ; les choix de langue propres aux avatars sont ignorés. Les préférences ne sont pas synchronisées entre ordinateurs. Le bouton de langue apparaît uniquement lors de la première confirmation d’installation si aucune langue n’est enregistrée. Les changements ultérieurs se font dans l’Inspector.

## Configurer un avatar

Sélectionnez dans la Hierarchy un avatar de la scène doté d’un VRC Avatar Descriptor, puis choisissez
**Unisaki Studio > Ajouter Kawaii Posing** ou **Ajouter Cool Posing**. Appliquez un préréglage
compatible lorsqu’il est proposé. L’Inspector comporte les onglets **Fonctions**, **Poses** et **Configuration de l'avatar**.
Choisissez les poses et commandes facultatives, ajustez-les à l’avatar, puis envoyez-le normalement.
Utilisez **Actualiser le précalcul** après une modification si vous réutilisez des données précalculées.

## Modifier le menu radial et créer des dossiers

Faites glisser les éléments de la liste vers la roue pour placer une même commande à plusieurs endroits. L’ajout d’une fonction désactivée l’active. Saisissez un nom de dossier, appuyez sur + et glissez-y vos éléments. Le sélecteur de poses affiche les poses actives par type. Pour utiliser une pose placée hors de son type d’origine, ouvrez son entrée dans le jeu et sélectionnez la pose qu’elle contient.

Un même élément peut figurer dans plusieurs menus. Mettre sa dernière copie à la corbeille désactive la fonction associée. Réactivez-la dans l’onglet des fonctionnalités pour restaurer l’élément.

## Manuels détaillés

Ouvrez le **Guide** dans l’Inspector du produit acheté pour consulter son guide hors ligne dans la langue choisie.
Le fichier `Documentation~/UserGuide.en.html` du produit décrit l’installation, l’adaptation à l’avatar,
les commandes VRChat, l’édition des poses, la mémoire des paramètres, les mises à jour et le dépannage.
Les noms des poses standards sont traduits à l’affichage ; les noms personnalisés et d’avatars, noms de fichiers d’assets,
noms d’objets enregistrés et identifiants de paramètres gardent leur orthographe d’origine.
Trente langues sont disponibles. L’Inspector fourni, les dialogues d’installation, les noms de poses standards
et les menus générés disposent de catalogues d’affichage complets pour chaque langue. La documentation hors ligne est fournie dans chaque langue sélectionnable.

Les [références rapides en 30 langues](../QuickReference/index.html) présentent les descriptions des fonctions et les tableaux de noms des poses standards. Ce sont des références concises ; utilisez la liste des langues pour accéder à la documentation complète.

## Licence et assistance

Utilisez l’installateur téléchargé depuis la boutique où vous avez acheté le produit. Les licences
conservent leur stockage existant par utilisateur dans le registre ou des fichiers, séparément d’EditorPrefs.
Lisez les conditions originales fournies dans le package. L’accord existant en anglais du système commun
est une traduction de référence ; les conditions de chaque produit sont également fournies séparément.

Assistance : https://help.unisakistudio.jp/
Manuels illustrés (japonais) : https://docs.unisakistudio.jp/

[🌐](index.md)
