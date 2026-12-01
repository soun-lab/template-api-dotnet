import { readFileSync } from "node:fs";
import { after, before, beforeEach, describe, test } from "node:test";
import { fileURLToPath } from "node:url";
import {
  assertFails,
  initializeTestEnvironment,
} from "@firebase/rules-unit-testing";
import { collection, deleteDoc, doc, getDoc, getDocs, setDoc } from "firebase/firestore";

const rulesPath = fileURLToPath(new URL("../../firestore.rules", import.meta.url));

// Os caminhos que a API grava, mais um que não existe (cobre o catch-all).
// Coleção nova na API entra aqui.
const paths = [
  ["items", "item-1"],
  ["qualquerColecao", "doc-1"],
];

let testEnv;

before(async () => {
  testEnv = await initializeTestEnvironment({
    projectId: "demo-api",
    firestore: { rules: readFileSync(rulesPath, "utf8") },
  });
});

beforeEach(async () => {
  await testEnv.clearFirestore();
  // O Admin SDK (a API) ignora as regras; aqui simula dados já gravados por ela.
  await testEnv.withSecurityRulesDisabled(async (context) => {
    for (const path of paths) await setDoc(doc(context.firestore(), ...path), { active: true });
  });
});

after(async () => {
  await testEnv.cleanup();
});

// O app e qualquer cliente só falam com a API; o banco nega tudo direto.
for (const [label, context] of [
  ["sem login", () => testEnv.unauthenticatedContext()],
  ["com login", () => testEnv.authenticatedContext("user-1")],
  ["com claim de admin", () => testEnv.authenticatedContext("admin-1", { admin: true })],
]) {
  describe(`cliente ${label}`, () => {
    for (const path of paths) {
      const where = path.join("/");
      test(`não lê ${where}`, async () => {
        await assertFails(getDoc(doc(context().firestore(), ...path)));
      });
      test(`não escreve ${where}`, async () => {
        await assertFails(setDoc(doc(context().firestore(), ...path), { active: false }));
      });
      test(`não apaga ${where}`, async () => {
        await assertFails(deleteDoc(doc(context().firestore(), ...path)));
      });
    }
    test("não lista os itens", async () => {
      await assertFails(getDocs(collection(context().firestore(), "items")));
    });
  });
}
