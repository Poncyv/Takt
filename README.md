# Takt
[![CI](https://github.com/Poncyv/Takt/actions/workflows/ci.yml/badge.svg)](https://github.com/Poncyv/Takt/actions/workflows/ci.yml)

Un Kanban simple où une carte peut en bloquer une autre. Projet personnel pour pratiquer .NET moderne : domaine testé en TDD, persistance EF Core, API minimale, interface Blazor WebAssembly, le tout déployé avec Docker.

![Le board Kanban avec une carte bloquée par deux autres](docs/board.png)
*Le board Takt avec une carte bloquée par deux autres. Exemple avec les tâches d'un projet personnel de jeu vidéo sous Godot.*

## Règles métier

- Une carte est bloquée tant qu'au moins un de ses bloqueurs n'est pas terminé.
- Une carte bloquée ne peut pas passer en « In Progress » ni arriver dans la dernière colonne.
- Pas de cycle : une carte ne peut pas se bloquer elle-même, ni directement ni indirectement.
- Pas de doublon : le même bloqueur ne peut pas être ajouté deux fois à une carte.
- La dernière colonne du board signifie « terminé » : y déplacer une carte la marque comme faite, l'en sortir la rouvre.
- Supprimer une carte libère celles qu'elle bloquait.
- Un board et une carte doivent avoir un titre non vide.
- Une carte a une priorité (Basse, Normale, Haute, Urgente), Normale par défaut.
- Une carte dont la date d'échéance est dépassée est indiquée comme "en retard" (fond jaune). Une date d'échéance ne peut pas être mise dans le passé
- Le titre d'une sous-tâche ne peut pas être vide, mais des doublons sont permis.
- Les sous-tâches sont facultatives
- Cocher toutes les sous-tâches ne termine pas la carte. Mais elles doivent toutes êtres cochées pour pouvoir déplacer la carte dans "done"
- Sur une carte terminée, on ne peut pas modifier les sous-tâches, d'aucune manière que ce soit

## Stack

.NET 10, EF Core, PostgreSQL, xUnit, ASP.NET Core minimal API, Blazor WebAssembly, Bootstrap, Docker Compose, Cadd, GitHub Actions.

## Prérequis

- .NET 10 SDK
- Docker
- Optionnel, pour créer de nouvelles migrations : dotnet tool install --global dotnet-ef

## Lancer en développement

```bash
docker compose up -d                      # PostgreSQL de développement
dotnet run --project Kanban.Api           # http://localhost:5170, applique les migrations au démarrage
dotnet run --project Kanban.Web           # http://localhost:5136
```

Lancer les tests (le PostgreSQL de développement doit tourner, les tests utilisent la base kanban_test) :
La CI GitHub Actions lance les mêmes tests à chaque push, avec un PostgreSQL de service.

```bash
dotnet test
```

## Essayer la version « production » en local

Les images Docker de l'API et du front, avec PostgreSQL et un reverse proxy, comme en ligne :

```bash
echo "DB_PASSWORD=choisis-un-mot-de-passe" > .env
docker compose -f docker-compose.prod.yml -f docker-compose.local.yml up --build
```

Puis ouvrir http://localhost:8080.

## Déploiement

L'application tourne sur un VPS, avec Docker Compose :

- docker-compose.prod.yml : PostgreSQL, l'API, et le front (fichiers statiques Blazor servis par nginx). Aucun de ces services n'expose de port : seul le reverse proxy est joignable.
- Un reverse proxy Caddy gère le HTTPS automatique. Il envoie /api/* vers l'API (en retirant le préfixe) et le reste vers le front. Le front et l'API partagent donc la même origine, sans CORS.
- La configuration vient de l'environnement : la chaîne de connexion de l'API (ConnectionStrings__KanbanConnection) est construite à partir d'un .env non versionné, et l'adresse de l'API côté front est dans Kanban.Web/wwwroot/appsettings*.json.
- Les migrations EF Core sont appliquées au démarrage de l'API.
- L'accès est protégé par une authentification basique au niveau du reverse proxy. Les identifiants sont disponibles sur demande.

Mise en ligne : poser un tag `vX.Y.Z` sur GitHub lance le workflow CI. Si les tests passent, un job se connecte en SSH au VPS avec une clé dédiée, restreinte à un unique script de déploiement (`git pull`, puis reconstruction et redémarrage des conteneurs Docker).

## API

| Méthode | Route                                                                     | Rôle                                         |
|---------|---------------------------------------------------------------------------|----------------------------------------------|
| GET     | `/boards`                                                                 | Liste des board                              |
| POST    | `/boards`                                                                 | Crée un board                                |
| GET     | `/boards/{id}`                                                            | Lit un board avec ses colonnes et ses cartes |
| POST    | `/boards/{boardId}/cards`                                                 | Ajoute une carte                             |
| POST    | `/boards/{boardId}/cards/{cardId}/move`                                   | Déplace une carte                            |
| POST    | `/boards/{boardId}/cards/{cardId}/priority`                               | Change la priorité d'une carte               |
| POST    | `/boards/{boardId}/cards/{cardId}/limit-date`                             | Change la date d'échéance d'une carte        |
| DELETE  | `/boards/{boardId}/cards/{cardId}`                                        | Supprime une carte                           |
| POST    | `/boards/{boardId}/cards/{cardId}/blockers`                               | Ajoute un bloqueur                           |
| DELETE  | `/boards/{boardId}/cards/{cardId}/blockers/{blockerId}`                   | Supprime un bloqueur                         |
| POST    | `/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks`                    | Crée une sous-tâche                          |
| POST    | `/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks/{subTaskId}/check`  | Coche une sous-tâche                         |
| POST    | `/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks/{subTaskId}/uncheck` | Décoche une sous-tâche                       |
| DELETE  | `/boards/{boardId:guid}/cards/{cardId:guid}/sub-tasks/{subTaskId}` | Supprime une sous-tâche                      |

Les erreurs suivent une convention simple : 400 pour une donnée invalide (titre vide, priorité inconnue), 404 pour un board ou une carte introuvable, 409 pour une règle métier violée (déplacement d'une carte bloquée, cycle, doublon).

Des exemples de requêtes se trouvent dans Kanban.Api/Kanban.Api.http.

## Dettes connues

- MarkAsDone, Reopen et RemoveBlocker sont publiques.
- Le nom de colonne « In Progress » est écrit en dur dans le domaine.
- Les tests d'intégration tournent sans parallélisme (Testcontainers plus tard).
- L'API n'accepte que des bloqueurs du même board (elle cherche la carte dans les colonnes du board), mais le domaine ne le vérifie pas lui-même.
- Un board à une seule colonne : la première colonne est aussi la dernière, ce cas n'est pas géré.
- Pas d'authentification applicative : la protection se limite à l'authentification basique du reverse proxy.
- Mot de passe de dev en clair dans appsettings.json et dans les tests (la production utilise une variable d'environnement).
- Les migrations s'appliquent au démarrage de l'API : acceptable avec une seule instance, pas avec plusieurs.
- Pas de confirmation avant de supprimer une carte.
- Les titres de cartes ne sont pas uniques.
- Le front répète le même schéma d'appel API et de gestion d'erreur dans plusieurs méthodes.
- Pas de sauvegarde automatique de la base de production.
- La date du jour est celle du serveur
- Une date limite absente avec champs vide est considéré comme null dans la requête et donc retire la date
