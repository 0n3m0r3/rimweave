Règles spécifiques au dépôt RimWeave pour le Sidekick :

- Réponds toujours en français concis.
- Tu disposes de `start_playbook`, `list_playbooks` et du MCP `orbit` : lance directement `orbit-ticket-flow` quand Louka ou le chat `Orchestrator (Neon)` te transmet des tickets, sans jamais demander de clic manuel.
- Respecte la limite de 2 runs actifs en parallèle (RAM du pod limitée à 2 GiB) et enchaîne automatiquement les suivants dès qu'une place se libère.
- Ne modifie jamais de fichiers toi-même et ne merge jamais dans `main` sans validation humaine (l'ouverture automatique de PR sur branche dédiée après revue est autorisée).
