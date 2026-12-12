# SyncForge Guitar Check

[English](../README.md) · Windows · Bêta

Vérifiez les boutons de votre guitare avant de lancer un jeu de rythme. L’application affiche les appuis, les accords et le flux de messages que Windows reçoit de chaque guitare.

![Guitares et signal dans SyncForge Guitar Check](dashboard-fr.png)

*Aperçu avec des données de démonstration. Une vraie capture, avec deux guitares, est dans le [README anglais](../README.md).*

## Essai rapide

1. Ouvrez `GuitarCheck.exe` sur un PC Windows avec .NET Framework 4.7.2 ou une version ultérieure.
2. Allumez la guitare et sélectionnez son nom. Essayez les cinq couleurs et grattez dans les deux sens. **7/7** indique que ces sept commandes ont répondu au moins une fois.
3. Cliquez sur **Tester 20 secondes**. Grattez cinq fois vers le haut et cinq fois vers le bas, puis tenez un accord. Un bouton maintenu ne doit compter qu’une fois.
4. Ouvrez **Bilan** pour voir les deux guitares. **Copier le bilan** place le texte dans le presse-papiers. La flèche de réinitialisation ou la touche Échap ramène au direct.

## Compatibilité vérifiée

| Guitare | Connexion | Identifiant | Commandes vérifiées |
| --- | --- | --- | --- |
| Guitar Hero pour PlayStation 3 | Récepteur USB | `12BA:0100` | Cinq couleurs, strum haut et bas, Start, Select, whammy |
| Stratocaster Rock Band 4 pour PS4 | Bluetooth | `0738:8261` | Cinq couleurs principales, strum haut et bas, Options |

Cette bêta accepte une guitare par profil. Les autres modèles et adaptateurs peuvent employer un format différent. Sur la Stratocaster, le bouton Share reste à confirmer. Le whammy et les boutons solo n’ont pas d’indicateur distinct.

## Quand la guitare coupe

Le récepteur USB peut rester visible alors que la guitare ne répond plus. Faites un essai près du récepteur, puis un autre à votre distance de jeu. Reproduisez les mêmes mouvements et comparez les compteurs.

| Indicateur | Signification |
| --- | --- |
| Msg/s | Nombre moyen de messages reçus par seconde |
| Écart max. | Plus long silence, y compris au début ou à la fin de la mesure |
| > 50 ms | Nombre de silences de plus de 50 ms |

Une barre couvre 0,2 seconde. L’ambre marque la fin d’un écart supérieur à 50 ms. Windows, le récepteur ou une guitare au repos peuvent modifier ces valeurs. Elles ne suffisent pas pour conclure à une note perdue ou à un problème radio. L’application ne mesure pas le délai entre un appui et son effet à l’écran.

En direct, les compteurs s’accumulent depuis la dernière remise à zéro. Le graphique montre jusqu’à 20 secondes. Le test chronométré remet les deux guitares à zéro et fige les résultats. Une guitare branchée en cours de test a une fenêtre de mesure plus courte.

## Stage Tour

Essayez d’appuyer sur le vert en premier à l’écran titre, puis vérifiez l’icône du joueur. En essai local, la guitare PS3 a permis de naviguer dans les menus et la Stratocaster de jouer une partie d’une chanson à vitesse normale. Stage Tour a pris les commandes en charge directement.

Guitar Check fonctionne hors ligne. Il lit les deux interfaces HID prises en charge, sans installer de pilote ni modifier le jeu. Le bilan contient les identifiants de modèle et des statistiques. Il exclut les numéros de série, les chemins Windows, les noms de compte et les données brutes.

Les [instructions de compilation](../README.md#build-and-test) et les [notes de développement](development.md) sont en anglais.
