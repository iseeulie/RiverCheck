# RiverCheck Tabs

[English](README.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Português (Brasil)** · [Русский](README.ru.md)

O RiverCheck Tabs verifica as abas abertas antes de uma sessão de pôquer. Você pode usar a extensão de forma independente ou exportar um resumo para o RiverCheck para Windows.

O **RiverCheck Tabs 1.0.1** exporta relatórios no formato v2. O RiverCheck para Windows **a partir da versão 1.0.0-rc.2**, incluindo a RC4, aceita os formatos v1 e v2. A versão 1.0.0-rc.1 só aceita v1. Os controles de processos, serviços e VPN da RC4 estão disponíveis apenas no aplicativo para Windows.

## Instalação no computador

Extraia o arquivo para uma pasta onde a extensão possa permanecer. Selecione a pasta que contém `manifest.json`. No pacote completo do código-fonte, ela se chama `extension`. Use uma cópia de uma fonte confiável. Esta versão ainda não está disponível nas lojas de extensões.

| Navegador | Como instalar |
| --- | --- |
| [Chrome](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world) | Abra `chrome://extensions`, ative o **Modo do desenvolvedor**, clique em **Carregar sem compactação** e escolha a pasta. |
| [Edge](https://learn.microsoft.com/en-us/microsoft-edge/extensions/getting-started/extension-sideloading) | Abra `edge://extensions`, ative o **Modo de desenvolvedor**, escolha a opção para **carregar uma extensão descompactada** e selecione a pasta. |
| [Brave](https://support.brave.app/hc/en-us/articles/360017909112-How-can-I-add-extensions-to-Brave) | Abra `brave://extensions`, ative o **Modo do desenvolvedor**, clique em **Carregar sem compactação** e escolha a pasta. |
| [Firefox](https://extensionworkshop.com/documentation/develop/temporary-installation-in-firefox/) | Abra `about:debugging#/runtime/this-firefox`, escolha **Carregar extensão temporária** e selecione `manifest.json`. Repita o procedimento depois de reiniciar o Firefox. A instalação permanente na edição padrão do Firefox exige a assinatura da Mozilla. |

## Como verificar as abas

1. Abra o **RiverCheck Tabs** e clique em **Verificar abas**. A extensão inicia em inglês. No alto da janela, escolha English, Deutsch, Español, Português (Brasil) ou Русский. As configurações de idioma e tema valem até você fechar a janela da extensão.
2. Expanda o resultado para localizar cada aba correspondente. As janelas são numeradas na ordem em que o navegador as informa. Em cada janela, a numeração das abas começa em um. Se você mudar as abas de posição, faça outra verificação. Verifique separadamente cada perfil e navegador.
3. **Fechamento recomendado** identifica ferramentas de pôquer conhecidas. **Verificar** inclui serviços de IA, ferramentas de comunicação e correspondências por nome. **Indefinido** indica acesso limitado ou uma possível correspondência por palavra-chave. As abas sem marcação não corresponderam a nenhuma regra. A verificação pode deixar passar ferramentas ou gerar falsos positivos. Ela não determina se você está seguindo as regras de um site.
4. Se quiser, clique em **Salvar JSON** e importe `RiverCheck-tabs.json` no RiverCheck para Windows. O relatório identifica os serviços encontrados. Confira o conteúdo antes de compartilhá-lo.

Em `app.gtowizard.com/solutions`, uma aba com o título “Dashboard – GTO Wizard” recebe a indicação **Fechamento recomendado**. Em `example.org`, o mesmo título recebe a indicação **Verificar** e o botão de fechamento fica oculto. Em arquivos locais ou quando o endereço está indisponível, alguns títulos exatos podem gerar uma recomendação de fechamento. Confira essas abas manualmente. A extensão também procura sinais de artigos e guias nos cinco idiomas.

## Como fechar uma aba

A verificação mantém todas as abas abertas. Se a opção estiver disponível, clique em **Fechar…** ao lado dos números da janela e da aba. Confira o nome do serviço e a posição da aba. Em seguida, escolha **Fechar aba** ou **Cancelar**. Você só pode selecionar uma aba por vez. Salvar ou importar um relatório nunca fecha abas.

Salve seu trabalho antes de prosseguir. Alterações não salvas podem ser perdidas. Se tiver dúvidas sobre qual aba está na lista, cancele e confira no navegador.

- **Verificar à mão** indica que a identificação se baseia no título, em palavras-chave ou em informações incompletas. A extensão só oferece a opção de fechar abas em domínios de serviços conhecidos.
- **Protegida** inclui abas ativas, fixadas, selecionadas, com áudio em reprodução, silenciadas, ocultas, descarregadas da memória, em carregamento ou com dados incompletos. As abas privadas ficam fora da verificação.
- Imediatamente antes de fechar a aba, a extensão confere de novo o ID, a janela, a posição, o endereço, o título e os critérios de proteção. Se a aba mudou ou ficou indisponível, a extensão não a fecha. O navegador usa operações distintas para consultar e fechar a aba, por isso ainda pode haver uma mudança nesse breve intervalo.
- Após cada tentativa, a extensão verifica a lista novamente. Se a atualização falhar, confira as abas no navegador e inicie outra verificação.

## Privacidade

A [permissão para acessar abas](https://developer.mozilla.org/en-US/docs/Mozilla/Add-ons/WebExtensions/API/tabs/query) dá acesso aos títulos e endereços das abas abertas. O navegador pode descrever essa permissão como acesso ao histórico de navegação. A extensão solicita a lista quando você clica em **Verificar abas** e a atualiza após uma tentativa de fechamento que você confirmou. Ela não executa tarefas em segundo plano, não faz solicitações de rede e não usa armazenamento persistente. Também não lê o conteúdo das páginas, as mensagens ou o histórico de navegação.

Enquanto a janela da extensão estiver aberta, os identificadores do navegador, as posições, os endereços e os títulos das abas que podem ser fechadas ficam na memória para conferência. Uma nova verificação substitui esses dados. Fechar a janela da extensão os descarta. O arquivo JSON opcional inclui apenas a versão do formato, o horário da verificação com precisão de minutos, nomes de serviços do catálogo, categorias e quantidades. Ele não contém endereços, títulos, posições das abas ou identificadores do navegador. O arquivo permanece na pasta de downloads até você excluí-lo.

## Exemplo de exportação

`scannedMinute` indica quantos minutos completos se passaram desde 1º de janeiro de 1970 às 00:00 UTC até a verificação. Salvar os mesmos resultados mais tarde mantém o horário original. Relatórios v1 não registram esse horário. Para atualizar os resultados, verifique as abas novamente e salve outro arquivo.

```json
{
  "format": "rivercheck-tabs-v2",
  "scannedMinute": 29453760,
  "total": 4,
  "neutral": 1,
  "items": [
    {
      "category": "Close",
      "service": "GTO Wizard",
      "count": 1
    },
    {
      "category": "Review",
      "service": "ChatGPT",
      "count": 1
    },
    {
      "category": "Unknown",
      "service": "Unidentified",
      "count": 1
    }
  ]
}
```

## Testes offline

Na raiz do código-fonte, execute `node extension/test.mjs` com Node.js 18 ou superior. Os testes usam uma janela simulada em memória e simulam as chamadas ao navegador. Eles não têm acesso a abas reais.
