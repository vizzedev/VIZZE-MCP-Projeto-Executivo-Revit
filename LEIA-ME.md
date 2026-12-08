# VZ Executivo — rotinas do projeto executivo no Revit

Suplemento do Revit 2025 com o menu **Rotinas do executivo** (aba *VZ Executivo*): o usuário marca o que quer fazer,
preenche os dados do projeto e clica em **Simular** ou **Aplicar**.
As rotinas ficam organizadas por **disciplina** (Layout, Implantação, Plantas de pavimento, Cobertura, Cortes, Fachadas,
Pontos elétricos e iluminação, Forro, Bancadas, Esquadrias, Paginação de piso, Folhas e Conferência). O menu lateral pode
ser retraído para só os ícones, e os **Dados do projeto** ficam recolhidos num item da lateral (com o número de dados que
faltam), abrindo sozinhos quando Simular/Aplicar precisa deles.
A janela não trava o Revit: pode ficar aberta ao lado do modelo ou ser recolhida (botão ⤡ ou minimizar) num ícone
flutuante sobre o Revit, que dá para arrastar; um clique no ícone abre a janela de novo. O **Esquadro**, personagem em
pixel art do VZ Executivo, fica no rodapé da janela (com um balão de comentários e o resumo da seleção) e no ícone
flutuante quando ela está recolhida. Ele está sempre se mexendo (respira, pisca, olha para os lados, dá pulinhos),
muda de jeito quando falta dado, enquanto as rotinas rodam, ao concluir e quando dá erro, e comenta a disciplina
escolhida e cada um desses momentos. Clicar nele mostra uma dica. No rodapé há também um chat com o **Esquadrinho**
(sem IA, funciona offline): "marcar cortes", "rua = Rua das Flores", "o que falta?", "simular", "o que deu errado?", "ajuda".
Depois de Simular/Aplicar, o **relatório** aparece no centro: resultado em destaque, passos feitos/com erro/pulados,
um cartão por rotina (as com erro já abertas, com a mensagem e "O que fazer") e o texto completo para copiar.

## Para os usuários
1. Baixe o instalador mais recente em **Releases** (`VZExecutivo-Instalador-<versão>.exe`).
2. Feche o Revit e rode o instalador (não pede administrador).
3. Abra o Revit: aba **VZ Executivo → Rotinas do executivo**.

Não precisa de Claude, skills nem do MCP do Revit. O suplemento se atualiza sozinho pela internet:
- **rotinas e menu**: ao abrir o menu (ou **Recarregar menu**) — valem na hora;
- **suplemento**: baixado ao abrir o Revit, entra na próxima abertura.

Sem internet, usa a última cópia baixada. Registros: `%LOCALAPPDATA%\VZExecutivo\atualizacao.log` e `lancador.log`.
Desinstalar: Configurações do Windows → Aplicativos → *VZ Executivo (suplemento do Revit)*.

## Estrutura
- `addin/` — suplemento (janela, catálogo do menu, compilador dos scripts, atualizador) e `menu.json`.
- `lancador/` — lançador que o Revit carrega; escolhe a versão mais nova do suplemento no computador.
- `skill/` — skill *executivo-revit* (Claude) e os scripts `.cs` das rotinas (`skill/scripts`).
- `instalador/` — instalador Inno Setup.
- `.github/workflows/suplemento.yml` — compila e publica o release quando muda `addin/`, `lancador/` ou `instalador/`.

## Publicar
- **Rotinas** (`skill/scripts/*.cs`, `addin/menu.json`): enviar ao `main` basta — os usuários recebem ao abrir o menu.
- **Suplemento**: subir `<Version>` em `addin/VZExecutivo.csproj` e enviar ao `main` — o GitHub gera o release e o instalador.
