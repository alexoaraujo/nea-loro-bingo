import { createRoot } from "react-dom/client";
import { PainelOperador } from "../src/PainelOperador";
import "../src/estilos.css";

const raiz = document.getElementById("root");
if (!raiz) throw new Error("Elemento raiz do teste E2E não encontrado.");

createRoot(raiz).render(
  <main>
    <PainelOperador
      token="token-e2e-nao-valido-fora-do-mock"
      aoAbrirRodada={(rodadaId) => {
        document.body.dataset.rodadaAberta = rodadaId;
      }}
    />
  </main>
);
