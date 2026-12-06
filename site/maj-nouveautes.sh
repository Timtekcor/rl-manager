#!/usr/bin/env bash
# Met à jour site/nouveautes.json : copie de la dernière version et des PR fusionnées.
# Le site l'utilise quand l'API GitHub ne répond pas (limite de 60 requêtes/heure sans compte).
# À lancer avant chaque PR (il faut gh connecté) : bash site/maj-nouveautes.sh
set -euo pipefail
R=Timtekcor/rl-manager
cd "$(dirname "$0")"
rel=$(gh api "repos/$R/releases/latest" --jq '{published_at, assets: [.assets[] | {name, size, updated_at}]}')
prs=$(gh api "repos/$R/pulls?state=closed&base=main&sort=updated&direction=desc&per_page=40" \
  --jq '[.[] | select(.merged_at) | {title, html_url, merged_at}] | sort_by(.merged_at) | reverse | .[:15]')
printf '{"rel":%s,"prs":%s}\n' "$rel" "$prs" > nouveautes.json
echo "nouveautes.json mis à jour"
