# Tela única, salvamento automático e ajuste guiado

## Intenção
Quem só quer que a caixa pare de cortar o começo do áudio deve resolver isso sem entender os termos internos. Nenhuma função existente é removida.

## Abordagens
- **A. Tela única (escolhida):** menos passos, todas as funções visíveis.
- **B. Assistente na primeira abertura:** orienta mais, porém é mais código para manter.
- **C. Quase tudo na bandeja:** rápido para quem já conhece, esconde a calibração.

## Desenho
- Status com o nome da saída e o interruptor de proteção.
- "Qual caixa proteger": uma lista só. "Automático" segue a saída padrão; "Sempre: X" fixa o dispositivo (mantido na lista mesmo desconectado).
- Tempo depois que o som para; iniciar com o Windows.
- "Ajustar o sinal": toca o teste, pergunta se os dois toques saíram inteiros; "não" sobe um nível e repete. A escolha manual do nível continua disponível.
- Sem botão Salvar. Salvar não zera a contagem em andamento.
- Abrir o executável de novo mostra a janela.

## Fora do escopo
Ajuste para FxSound com caixa fixa (depende de teste com o hardware), falhas momentâneas de áudio, troca de tema com o app aberto.
