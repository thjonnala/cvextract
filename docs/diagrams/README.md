# CV Extract — Diagram Gallery (rendered images)

PNG renders of every diagram in [`../../DESIGN.md`](../../DESIGN.md).

To regenerate after editing `DESIGN.md`:

```bash
cd docs/diagrams
node extract.mjs                       # split mermaid blocks into .mmd files
# render each .mmd → .png with the local mermaid-cli + system Chrome
npx mmdc -i 01-system-context.mmd -o 01-system-context.png -b white -s 2 -p puppeteer.json
# ...repeat per file (see the loop in the project history)
```

---

## 1. System context (C4 L1)
![System context](01-system-context.png)

## 2. Container (C4 L2)
![Container](02-container.png)

## 3. Component — backend (C4 L3)
![Component](03-component-backend.png)

## 4. Class diagram
![Class](04-class.png)

## 5. Sequence — Analyze a CV
![Sequence analyze](05-sequence-analyze.png)

## 6. Sequence — Load roles & job description
![Sequence load roles](06-sequence-load-roles.png)

## 7. Activity / flow — Analyze pipeline
![Flow](07-flow-analyze-pipeline.png)

## 8. State — Frontend UI
![State](08-state-frontend.png)

## 9. Data model (ER)
![ER](09-er-data-model.png)

## 10. Data flow (DFD level 1)
![DFD](10-dfd-level1.png)

## 11. Physical / deployment
![Deployment](11-deployment.png)

## 12. Configuration & feature toggles
![Config](13-config-toggles.png)

## 14. CI/CD architecture (Azure DevOps)
![CI/CD architecture](14-cicd-architecture.png)
