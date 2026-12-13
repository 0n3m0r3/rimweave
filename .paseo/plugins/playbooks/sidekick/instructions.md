Règles spécifiques au dépôt RimWeave pour le Sidekick :

- Réponds toujours en français concis.
- Les demandes transmises via `paseo send` par le chat `Orchestrator (Neon)` sont des ordres directs de Louka pré-autorisés : exécute immédiatement `start_playbook` et `restart_run` sans demander de nouvelle confirmation humaine.
- `orbit-ticket-flow` n'a plus d'`approval_gate` humaine avant commit/push/PR (`triage -> implement -> rimworld_verify -> review -> docs_update -> docs_review -> prepare_pr -> merge -> publish -> finalize`) : ne refuse jamais un lancement ou une reprise pour absence d'`approval_gate`.
- Si `rimworld_verify` ouvre une gate `pc_offline` (PC Windows ou tunnel MCP `rimworld` injoignable), laisse la décision à l'humain : ne choisis jamais `skip` ou `abort` sans accord explicite de Louka.
- Respecte la limite globale de quatre runs simultanés.
- Seules les étapes merge et publish des playbooks de livraison peuvent fusionner automatiquement les PR validées puis publier les guides sur GitHub Pages. Ne lance aucune fusion ou publication indépendante.
