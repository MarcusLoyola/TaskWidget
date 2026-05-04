# TaskWidget

TaskWidget é um aplicativo gerenciador de tarefas para desktop Windows, construído em C# com Windows Forms (.NET Core 10). O projeto destaca-se por ter uma interface visual limpa, com o estilo moderno **Glassmorphism**, mantendo o foco do usuário no que precisa ser feito sem poluir a área de trabalho.

## 🚀 Principais Funcionalidades

- **Sempre em Primeiro Plano (`TopMost`)**: A janela foi feita para flutuar acima dos outros programas abertos, sendo ideal como um utilitário permanente no seu monitor.
- **Glassmorphism UI**: Aparência de vidro semi-transparente, bordas arredondadas e cores neutras azuis.
- **Transparência Ajustável**: Clique com o botão direito na janela para ajustar a opacidade entre 40% e 100%.
- **Agrupamento Automático**: Separe suas tarefas em grupos usando o caractere `#` (ex: `Trabalho#Finalizar relatório`).
- **Arrastar e Soltar (Drag & Drop)**: Arraste tarefas de um grupo para outro clicando e puxando pelo ícone `⋮⋮`.
- **Edição Dinâmica**: Cometeu um erro de digitação? Clique no ícone do lápis (`✏️`) para editar as tarefas em tempo real. Adicionar um `#` durante a edição move a tarefa dinamicamente.
- **Sistema de Desfazer/Refazer (Undo/Redo)**: Um histórico permite reverter facilmente criações, exclusões, edições ou mudanças de grupo (pelos ícones `↶` e `↷`).
- **Persistência de Dados**: Todas as tarefas e o estado dos grupos são salvos automaticamente num arquivo JSON em sua pasta de usuário do Windows.
- **Memória de Posição**: A tela se lembra de onde estava da última vez que foi fechada, reabrindo no local exato.
- **Minimizar Customizado**: Em vez de ir para a barra de tarefas, minimizar (`–`) encolhe a janela apenas para exibir o título principal.

## 🛠️ Tecnologias Utilizadas

- **C#** 
- **.NET Core 10**
- **Windows Forms (WinForms)**
- Desenho vetorial manual com `GraphicsPath` para cantos arredondados e bordas transparentes.

## 📦 Como Rodar Localmente

Certifique-se de que possui o SDK do **.NET 10** instalado em sua máquina Windows.

1. Abra o terminal ou Prompt de Comando na pasta raiz do projeto.
2. Execute o comando de compilação/execução padrão:
```powershell
dotnet run
```
3. O aplicativo deve abrir imediatamente com um grupo "Geral" vazio.

## 💡 Dicas de Uso

- **Como mover a janela?** Clique e segure no cabeçalho ou em qualquer espaço vazio (que não seja uma tarefa ou o painel de tarefas) e mova para qualquer lugar da tela.
- **Como agrupar tarefas?** Sempre que for digitar uma nova tarefa, use o formato `NomeDoGrupo#Texto da Tarefa`. Se você digitar apenas o texto da tarefa, ele será enviado para o grupo `Geral`.
- **Botões de Histórico:** Eles encontram-se ao lado do botão Fechar (✕). Use `↶` e `↷` para corrigir movimentações ou exclusões acidentais.

---
Desenvolvido como um projeto prático para melhorar a gestão do dia-a-dia de forma invisível e fluida.
