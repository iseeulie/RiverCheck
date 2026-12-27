# RiverCheck

[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Português (Brasil)** · [Русский](README.ru.md)

[Baixar para Windows](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.2/RiverCheck-1.0.0-rc.2-win-x64.zip) · [Extensão para o navegador](https://github.com/iseeulie/RiverCheck/releases/download/v1.0.0-rc.2/RiverCheck-1.0.0-rc.2-tabs.zip) · [Informar erro de detecção](https://github.com/iseeulie/RiverCheck/issues/new?template=detection.yml)

Antes de abrir o cliente de pôquer, confira quais aplicativos e abas do navegador continuam abertos. O RiverCheck identifica ferramentas como **PioSOLVER**, **ChatGPT** e **OBS Studio**, explica cada sugestão e deixa você decidir o que fechar. A verificação é feita no próprio computador, no Windows.

A **1.0.0-rc.2** é uma versão preliminar para Windows 10 e 11 x64 com .NET Framework 4.8. O executável ainda não tem assinatura digital. O pacote inclui os códigos SHA-256 para verificar a integridade dos arquivos.

> **Versão de teste.** A precisão em diferentes computadores ainda está em avaliação. Consulte a [lista de verificação](docs/testing.md) e teste o fechamento em janelas e abas sem dados importantes.

![O RiverCheck recomenda fechar o PioSOLVER e mostra os dois processos](docs/preview.png)

O aplicativo inicia em inglês. Em **Settings → Language** (Configurações → Idioma), escolha inglês, alemão, espanhol, português do Brasil ou russo e clique em **Done** (Pronto). Em **Geral**, você pode ativar o modo escuro e atualizar o catálogo. A extensão tem um seletor de idioma próprio.

## Novidades da RC2

- Em **Filtrar aplicativos**, clique em um número para ver apenas esse grupo. Clique novamente para remover o filtro. Os totais incluem todos os aplicativos mesmo durante uma busca.
- O indicador de abas mostra se elas foram verificadas e se o resultado pode estar incompleto. Depois de cinco minutos, aparece **Verificar de novo**. Atualizar os processos mantém o horário da verificação das abas.
- O **RiverCheck Tabs 1.0.1** registra o horário da verificação com precisão de um minuto. Relatórios antigos mostram **Horário desconhecido**. Atualize o aplicativo antes de importar novos relatórios.
- Se um processo tiver várias janelas ou se a janela tiver mudado, feche-a manualmente. O RiverCheck confirma a identidade da janela antes de solicitar o fechamento.
- O RiverCheck reconhece o PioViewer mesmo sem dados do produto e identifica mais termos em alemão, espanhol e português relacionados a ferramentas de pôquer e assistentes de IA.

## Antes de jogar

1. Baixe `RiverCheck-1.0.0-rc.2-win-x64.zip` na [página da versão](https://github.com/iseeulie/RiverCheck/releases/tag/v1.0.0-rc.2), extraia o arquivo e execute `RiverCheck.exe` com uma conta de usuário padrão antes de abrir o cliente de pôquer. Não é preciso instalar o aplicativo.
2. Em **Apps**, selecione uma linha para ver a explicação, os nomes dos processos, as informações disponíveis sobre o fornecedor, os módulos e os processos relacionados. Em **Processos**, cada processo aparece separadamente, inclusive os do sistema e os que rodam em segundo plano. Pesquise pelo nome ou PID. O filtro **Marcados** mostra os resultados em vermelho e laranja.
3. Em **Abas**, clique em **Verificar títulos das abas** ou importe um relatório da extensão. Uma aba com o título “Dashboard – GTO Wizard” recebe a recomendação **Fechar**. Uma aba do ChatGPT recebe a marcação **Verificar** para que você confira o que está aberto.
4. Salve seu trabalho. Saia dos aplicativos manualmente ou clique em **Fechar janela** e confirme o fechamento da janela escolhida. Clique em **Atualizar** para obter uma nova lista. A atualização automática verifica os processos a cada 15 segundos enquanto a janela não estiver minimizada. Em **Alterações**, veja quais aplicativos apareceram, desapareceram ou foram reiniciados entre duas verificações. Verifique as abas novamente em separado.
5. Antes de jogar, clique em **Sair do RiverCheck** e feche a janela da extensão. O aplicativo não instala serviços em segundo plano, não cria uma entrada na inicialização do Windows e não adiciona um ícone à bandeja do sistema. A extensão continua instalada até você removê-la e não faz verificações em segundo plano.

## Controles de janelas e abas

- **Fechar janela** envia uma solicitação normal de fechamento a uma única janela compatível, após sua confirmação. Confira o executável, o PID e o caminho do arquivo. O aplicativo pode pedir para salvar alterações, minimizar para a bandeja do sistema ou continuar aberto. O RiverCheck verifica o resultado e mostra o que aconteceu. Uma solicitação registrada em **Alterações** não comprova que o aplicativo foi encerrado. Não há encerramento forçado nem ações em lote.
- Se um grupo tiver vários processos com janelas que podem ser fechadas, escolha um em **Processos**. A ação pode estar indisponível para processos em segundo plano, janelas inacessíveis ou programas protegidos. O RiverCheck exclui dessa ação os clientes de pôquer conhecidos, as VPNs, os componentes do Windows e o próprio processo. Antes de enviar a solicitação, ele confere novamente a identidade do processo e a conta de usuário à qual pertence.
- **Apps instalados** abre as Configurações do Windows. Lá você decide o que desinstalar. O RiverCheck não remove arquivos.
- Para fechar uma aba em segundo plano, abra o **RiverCheck Tabs**, inicie uma verificação e expanda o serviço correspondente. Confira o número da janela e o da aba. Se a opção estiver disponível, clique em **Fechar…** e confirme. As abas ativas, fixadas e outras [abas protegidas](extension/README.pt-BR.md#como-fechar-uma-aba) devem ser fechadas manualmente. Para fechar só uma aba, mantenha a janela do navegador aberta. O aplicativo para Windows nunca fecha abas com base em um título ou relatório importado.

## Como ler os resultados

| Marcação | Ação sugerida |
| --- | --- |
| 🔴 Fechar | Salve seu trabalho e saia da ferramenta de pôquer identificada antes de jogar. |
| 🟠 Verificar | Confira o que o programa faz. A marcação pode indicar IA, Python, macros, captura de tela, acesso remoto ou uma correspondência indireta. |
| 🟡 Indefinido | Há poucos dados para uma conclusão. Confira o fornecedor e a finalidade do programa. Mantenha os processos do sistema que você não reconhece em execução. |
| 🟢 Manter | Nenhuma ação imediata sugerida. Quando necessário, confira as configurações de compartilhamento de tela, macros ou acesso à rede. |

O RiverCheck avalia os programas em execução sem usar perfis específicos de cada sala de pôquer. Consulte as regras atuais do site em que você joga. Nenhuma marcação garante conformidade com as regras ou proteção contra restrições na conta. Ao detectar um cliente de pôquer conhecido, o aplicativo pula a verificação dos módulos, limpa os resultados das abas e pede que você saia do RiverCheck. Alguns clientes podem passar despercebidos.

## Duas formas de verificar as abas

- **Aplicativo para Windows**. Quando você solicita a verificação, o RiverCheck usa a API Windows UI Automation para consultar os títulos disponíveis. Janelas anônimas podem aparecer na lista. Os resultados de janelas minimizadas ou inacessíveis podem estar incompletos. A verificação tem limites de 16 janelas, 500 abas e cerca de seis segundos de espera. Quando um título parece ser um endereço, o aplicativo pode exibir apenas o nome de um serviço reconhecido. Os demais endereços são descartados.
- **[RiverCheck Tabs](extension/README.pt-BR.md)** verifica domínios e títulos nas janelas normais do perfil atual do navegador. O pacote ZIP completo inclui a pasta `extension` para Chrome, Edge, Brave e Firefox. No Firefox, a instalação em modo de desenvolvedor é temporária. Faça uma verificação separada em cada perfil. Ao importar um resumo em JSON do computador, os resultados anteriores são substituídos. Exporte novamente após qualquer alteração.
- Se o navegador ficar lento ou parar de responder, interrompa a verificação de títulos e confira as abas manualmente ou pela extensão.

![Exemplo de resumo das abas no modo escuro](docs/preview-tabs.png)

## Precisão e privacidade

- As regras levam em conta nomes, descrições de produtos, caminhos dos arquivos, módulos específicos e vínculos disponíveis entre processos pai e filho. O Windows usa o cache local para verificar assinaturas digitais incorporadas. O fornecedor confirmado pela assinatura pode ser diferente da empresa indicada nos metadados do arquivo. Para nomes desconhecidos, um pequeno classificador Naive Bayes usa exemplos incluídos no código-fonte. Ele não aprende com sua atividade. Pode haver falsos positivos e ferramentas que passam despercebidas.
- Processos protegidos, serviços do sistema e outras contas de usuário costumam disponibilizar poucas informações. O aplicativo não consegue determinar se um script está analisando mãos de pôquer. Ele não lê o conteúdo das páginas, mensagens, histórico de navegação ou senhas. A presença de um adaptador de rede, por si só, não confirma que o tráfego passa por uma VPN.
- Em **Relatório**, você pode gerar um resumo apenas com as quantidades. O relatório completo opcional contém nomes de aplicativos, IDs de processos e alterações. Os relatórios do aplicativo para Windows omitem abas e caminhos de arquivos. Enquanto a janela da extensão está aberta, ela mantém temporariamente na memória os identificadores, títulos e endereços necessários para conferir a aba escolhida. O JSON da extensão contém nomes dos serviços reconhecidos, categorias, quantidades e o horário da verificação sem os segundos. Não anexe relatórios pessoais a chamados públicos.
- A pasta `%LOCALAPPDATA%\RiverCheck` pode conter o idioma e o tema (`appearance.txt`), lembretes pessoais (`marks.txt`), o catálogo atualizado (`catalog.tsv`) e uma lista opcional de executáveis adicionais (`review.txt`, um caminho absoluto por linha). O histórico das verificações fica na memória.
- O RiverCheck não coleta telemetria. As configurações incluem cinco idiomas, temas claro e escuro e [atualizações manuais do catálogo](docs/updates.md). Ao clicar em **Consultar GitHub**, o aplicativo solicita um arquivo de dados sem enviar listas de programas ou abas. Baixe as novas versões do executável e da extensão separadamente. Os links para versões e para informar erros abrem o GitHub no navegador.

## Compilação a partir do código-fonte

Execute os comandos a seguir na raiz do repositório em um computador com Windows x64, o compilador do .NET Framework 4.8 e o WPF. Os testes da extensão exigem Node.js 18 ou superior.

```powershell
.\build.cmd
.\test.cmd
node extension/test.mjs
.\scripts\Package.ps1 -Version 1.0.0-rc.2
```

O executável é gerado em `bin` e os pacotes da versão em `bin\release`. Consulte os [testes manuais](docs/testing.md) e as [instruções de assinatura digital para o fornecedor](docs/signing.md).
