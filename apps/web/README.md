# Aplicação Web — NEA Loto Bingo Online

Painel responsivo React + TypeScript, em português do Brasil, preparado para navegador desktop e dispositivos móveis.

## Requisitos

- Node.js 24 ou superior.
- API NEA Loto Bingo acessível por HTTPS.
- Aplicação OIDC do tipo SPA, com Authorization Code + PKCE.
- Token emitido para a audiência configurada na API.

## Configuração

Copie o arquivo de exemplo de ambiente para .env.local e configure:

- VITE_API_URL: URL base da API. Vazio utiliza o proxy local do Vite.
- VITE_OIDC_AUTHORITY: autoridade/issuer do provedor OIDC.
- VITE_OIDC_CLIENT_ID: identificador público da aplicação SPA.
- VITE_OIDC_AUDIENCE: audiência da API.
- VITE_OIDC_REDIRECT_URI: URI de retorno cadastrada no provedor; por padrão usa a origem atual.

Não inclua segredo de cliente no frontend. Aplicações SPA são clientes públicos e usam PKCE.

## Execução local

Comandos: npm install e npm run dev.

O proxy de desenvolvimento direciona /api e /hubs para https://localhost:7001. Ajuste o proxy em vite.config.ts se a API usar outra porta.

## Testes e build

Comandos: npm test, npm run build e npm run preview.

## Funcionalidades do painel

- Autenticação OIDC.
- Perfil público mínimo do jogador.
- Catálogo de salas públicas e rodadas; abertura por identificador.
- Painel de operador para criar/inativar salas, criar rodadas, transicionar estados, associar jogadores, distribuir cartelas e solicitar sorteios.
- Painel de auditoria para Administrador/Auditor consultar marcações manuais e reivindicações confirmadas/rejeitadas.
- Reivindicação de prêmio por cartela; o servidor só confirma uma vitória já registrada pela apuração automática.
- Cartela tradicional 3x9 e visão compacta 3x5 da mesma cartela.
- Marcações calculadas pelo servidor a partir das bolas persistidas e atualizadas após cada novo evento recuperado.
- Solicitações manuais auditáveis; o servidor valida o número e a cartela, sem aceitar alteração local do resultado oficial.
- Histórico das bolas e grade 1..90.
- Etapas tradicionais: uma linha, duas linhas e cartela cheia.
- Exibição de todos os ganhadores simultâneos.
- SignalR com reconexão automática e recuperação de eventos por cursor.
- Painel público somente leitura em /?publica={rodadaId}, sem autenticação, limitado a rodadas de salas públicas.
- PWA com cache somente do shell estático; APIs e Hub não são armazenados offline.

## Limitações atuais

- O painel público atualiza por consulta periódica de 3 segundos; ainda não usa Hub público.
- A interface foi testada no CI automatizado, mas ainda não passou por homologação E2E em navegadores e dispositivos reais.
- O painel depende de API, OIDC e SignalR configurados e ainda não foi homologado com tenant real.
- A consulta das etapas usa atualização periódica; a notificação SignalR já solicita replay dos eventos.
- Ainda não há painel administrativo completo nem relatórios gerenciais. O painel de auditoria disponível cobre marcações manuais e reivindicações, mas não substitui a trilha integral de administração.
- O service worker não armazena dados pessoais nem respostas de API.
- O frontend não altera diretamente marcações oficiais nem declara ganhadores; toda validação é feita no servidor.
