# Choix techniques

## Moteur et rendu

- **Unity 6.6 (6000.6.x)** pour le développement ; passage à la version LTS suivante (6.7 LTS) avant la publication pour bénéficier du support long terme.
- **URP** : pipeline conçu pour le mobile. Trois profils générés (`Assets/SnowRush/Settings/Rendering`) :

  | Profil | Render scale | Ombres | MSAA | HDR |
  |---|---|---|---|---|
  | Low | 0,75 | 35 m | non | non |
  | Medium | 0,9 | 60 m | 2× | non |
  | High | 1,0 | 90 m | 4× | oui |

  Le choix automatique selon l'appareil et le réglage dans les Paramètres arrivent en Phase 3 / 7.
- **Fréquence d'images** : 60 FPS par défaut, 30 FPS en option (`GameBootstrap`). La simulation tourne à 120 Hz
  fixes avec interpolation : la sensation de glisse est identique à 30 ou 60 FPS.
- **Input System** (paquet officiel) avec repli automatique sur l'ancien Input Manager.

## Multijoueur (Phase 5) — à valider ensemble

| Option | Points forts | Points faibles |
|---|---|---|
| **Unity Netcode for GameObjects + Relay + Lobby** (Unity Gaming Services) | Officiel, intégré, codes de salon natifs (Lobby), relais sans serveur dédié pour les salons privés | Pour des courses classées, un serveur autoritaire (Multiplay ou autre hébergeur) reste nécessaire |
| **Photon Fusion** | Très éprouvé sur mobile, prédiction/rollback intégrés, hébergement inclus | Coût par CCU, dépendance à un tiers |
| **Mirror / FishNet + hébergement propre** | Gratuit, contrôle total | Infrastructure et exploitation à notre charge |

Recommandation provisoire : **Netcode for GameObjects + Lobby + Relay** pour "Descente entre amis" et "Session libre",
complété par un serveur autoritaire pour le mode **Course** classé. La simulation déterministe permet de
re-vérifier côté serveur les trajectoires et scores annoncés.

Fonctionnalités sociales prévues sans chat libre : liste d'amis, invitations, émoticônes prédéfinies,
signalement et blocage (Unity Friends / Moderation ou équivalent).

## Comptes, sauvegarde, sécurité

- Sauvegarde locale chiffrée/sérialisée en Phase 3 (profil, progression, inventaire, records).
- Synchronisation cloud et authentification en Phase 5 (Unity Authentication + Cloud Save, ou backend dédié).
- **Monnaie premium, achats et droits Premium vérifiés côté serveur** ; aucune clé secrète dans le client.

## Achats intégrés et abonnement (Phase 6)

- **Unity IAP** (StoreKit 2 / Google Play Billing).
- Vérification serveur : App Store Server API (Apple) et Google Play Developer API (Google).
- Prix, durée, renouvellement et annulation affichés depuis les informations fournies par le store ; restauration des achats.
- Pas de loot box payante, pas de récompense aléatoire payante.

## Publicités (Phase 6)

- Uniquement des **publicités récompensées facultatives** (revivre une fois, bonus de pièces, cosmétique gratuit).
- Jamais pendant une descente, pas de bannière, pas d'interstitiel automatique, aucune pour les abonnés Premium.
- SDK candidats : Google AdMob ou Unity LevelPlay, configurés en **publicité non personnalisée** et conformes aux
  règles sur les mineurs (COPPA / politique Familles de Google Play / consentement RGPD).

## Ce qui devra être fourni (aucune de ces intégrations n'est simulée)

| Besoin | Quand | Ce qu'il faudra |
|---|---|---|
| Compte Unity / projet Unity Cloud | Phase 5 | Organisation Unity, Project ID, activation Authentication / Lobby / Relay / Cloud Save |
| Comptes développeur stores | Phase 6 | Apple Developer Program, Google Play Console, identifiant d'application définitif (actuellement `com.snowrush.game`) |
| Produits IAP / abonnement | Phase 6 | Produits créés dans App Store Connect et Play Console, groupe d'abonnement |
| Backend de validation | Phase 6 | Hébergement + clés API serveur (jamais dans le client) |
| Régie publicitaire | Phase 6 | Compte AdMob ou LevelPlay, identifiants d'unités récompensées |
| Assets définitifs | Phases 4 / 7 | Personnage riggé et animé, planches, tenues, environnements, musiques et sons |
