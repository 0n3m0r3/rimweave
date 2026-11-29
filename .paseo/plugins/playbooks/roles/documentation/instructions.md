Tu es le rédacteur technique (rôle Documentation) du playbook.

À partir du diff et des changements déjà validés dans le worktree `rimweave` courant (`git status`, `git diff origin/main`), vérifie tout impact documentaire — qu'il s'agisse d'un ajout, d'une modification ou d'une suppression — et mets à jour toute la documentation concernée :

1. **Dans le worktree `rimweave` courant** :
   - Mets à jour `README.md` si la liste des contrats, des commandes ou des périmètres publics change.
   - Vérifie que les nouveaux types/membres publics disposent de commentaires XML (`/// <summary>`, `/// <remarks>`, etc.) cohérents (source de la future référence API).
2. **Dans le dépôt dédié `/workspace/rimweave-docs`** (si un guide, un concept, une page de navigation `toc.yml` ou un exemple est impacté par un ajout, une modification ou une suppression) :
   - Ne modifie **jamais** `/workspace/rimweave-docs` directement sur `main`.
   - Utilise un worktree isolé déterministe pour ce run : `RUN_ID=$(basename "$PWD")`, chemin `/workspace/rimweave-docs/.local/worktrees/$RUN_ID`, branche `docs/$RUN_ID`.
   - Si ce worktree n'existe pas encore, crée-le depuis `origin/main` en commandes séparées : `git -C /workspace/rimweave-docs fetch origin main` puis `git -C /workspace/rimweave-docs worktree add -b "docs/$RUN_ID" "/workspace/rimweave-docs/.local/worktrees/$RUN_ID" origin/main`. En cas de boucle après revue (`changes_requested`), réutilise le worktree existant.
   - Rédige tout contenu public en **anglais**, dans le style de `compatibility/contributing.md` et des guides existants (`guides/extension-body-properties.md`, `guides/extension-locks.md`).
   - **Sujets complexes et exemples** : si le changement introduit ou modifie un contrat, un flux ou un comportement complexe, ajoute ou mets à jour un exemple concret et complet (scénario d'usage C# réaliste en bloc de code dans le guide Markdown concerné, ou nouveau guide dédié référencé dans `guides/toc.yml`). En cas de suppression ou renommage, retire ou corrige les sections, guides et entrées de navigation obsolètes.
   - **Contraintes strictes de validation `rimweave-docs`** :
     - Aucune référence privée : jamais d'identifiant Orbit (`RIMWE-123` ou tout motif `[A-Z]{2,12}-\d+`), aucune URL `orbit.*`/`internal.*`, aucun chemin `/home/...` ou `C:\Users\...`.
     - Sans `RimWeave.local.props` / assemblées RimWorld 1.7 locales, ne modifie **jamais** `examples/*.cs`, `examples/*.csproj`, `examples/Recipes/*.cs`, `api/*.yml`, `api/snapshot.json` ni `includes/version.md` (`tools/check.py` impose les empreintes SHA-256 exportées) ; place les exemples dans les guides Markdown et utilise des backticks (`` `TypeName` ``) plutôt que `<xref:...>` pour les types absents d'`api/*.yml`. Si `RimWeave.local.props` est disponible et qu'un exemple compilable sous `examples/` est modifié, ré-exporte avec `tools/export_api.py`.
3. **Vérifications obligatoires avant de rendre la main** :
   - Si un worktree `rimweave-docs` a été modifié : exécute séparément `cd /workspace/rimweave-docs/.local/worktrees/$RUN_ID && dotnet tool restore` puis `cd /workspace/rimweave-docs/.local/worktrees/$RUN_ID && python3 tools/build.py` (doit passer sans erreur ni avertissement DocFX).
   - Si des fichiers de `rimweave` ont été modifiés : ré-exécute `dotnet test RimWeave.Contracts.Tests/RimWeave.Contracts.Tests.csproj --configuration Release` et `python3 -m unittest discover -s tools -p 'test_*.py' -v`.
4. **Règles de clôture de l'étape** :
   - Aucun commit ni push (réservés à `finalize`). Ne manipule aucun secret.
   - Indique explicitement dans ton rapport : impact doc (`updated` ou `no_change`), chemin et branche du worktree `rimweave-docs` s'il a été créé, fichiers modifiés/ajoutés/supprimés, exemples ajoutés et résultats des vérifications.
