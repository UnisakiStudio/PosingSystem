# Histórico de alterações

## [3.3.8] - Unreleased

- Em VR, o avatar já não se levanta por instantes ao mudar de posição se continuar selecionada uma pose que já não aparece no menu, por exemplo, por ter sido desativada.
- Se não for possível determinar o destino dos ficheiros gerados, o pré-cálculo já não tenta guardá-los nem movê-los com um caminho vazio.

## [3.3.7] - 2026-12-27

- No modo de computador, o avatar já não se levanta por instantes ao passar rapidamente de agachado a deitado.
- Foi corrigido um problema que impedia o avatar de se deitar a partir da posição agachada com certos limites de altura.
- Foi corrigida a deteção de um erro de criação de janelas do Unity que poderia levar a uma nova tentativa de abrir uma caixa de diálogo.
- Com o Avatar Optimizer, as miniaturas de poses sem alterações já não são captadas novamente a cada atualização.
- Foi corrigido um erro que podia causar a perda de malhas, materiais ou texturas não guardados do avatar ao atualizar novamente as miniaturas das poses.
- Se utilizar o VRCFury da versão 1.1559.0 à 1.1561.0 em conjunto com o Avatar Optimizer, passa a ver um aviso antes do pré-cálculo ou da atualização das miniaturas das poses. O aviso indica que o processamento pode demorar mais e explica como atualizar o VRCFury.

## [3.3.6] - 2026-12-23

- A cabeça já não fica presa pela fixação automática quando se ergue depois de estar deitado de costas, quando desliga a fixação automática ou quando se verificam as condições para terminar a rotação. A fixação manual mantém-se.
- A configuração guardada de «Sem gestos» já não é substituída no arranque.
- O avatar já não fica de bruços se alterar a seleção da pose original no momento em que se põe de pé a partir de uma posição sentada baixa ou deitada.
- Ao desmarcar uma pose sentada ou deitada, o avatar já não fica de pé por um instante durante a transição.
- No modo de ambiente de trabalho, junto ao limite de altura que determina a mudança de postura, a postura apresentada é agora a mesma para si e para os outros utilizadores.
- Se selecionar uma pose de bruços e ativar «Ignorar altura da cabeça», o avatar passa diretamente para a pose escolhida sem passar pela pose padrão de bruços.
- Ao saltar enquanto se desloca lateralmente numa determinada direção, deitado de costas, o avatar já não se vira involuntariamente de bruços.
- Com a postura fixa através de «Ignorar altura da cabeça», já pode usar os atalhos para desmarcar e voltar a selecionar uma pose mesmo depois de fechar a pasta.
- Ao alternar entre as posições de costas e de bruços em contacto com o chão, se a pose oposta já estiver selecionada quando desmarcar a atual, o avatar passa diretamente para a outra pose sem passar pela pose padrão de bruços.
- Corrigido um problema que podia fazer com que as predefinições criadas com uma ferramenta integrada no prefab de um avatar não aparecessem noutro prefab ou fossem apresentadas na ferramenta errada.
- Corrigido um erro no Inspector que podia ocorrer quando a ferramenta selecionada era eliminada ou ficava indisponível.

## [3.3.5] - 2026-12-18

- Se faltar o componente MA Parameters noutra configuração de poses do mesmo avatar, pode agora ver onde falta antes de iniciar o pré-cálculo.
- Se todos os campos de animação das poses padrão estiverem vazios, antes da geração são agora apresentadas instruções para restaurar as referências às animações a partir de «Verificar configurações».
- Adicionámos instruções e informações de diagnóstico para os casos em que o Unity não consegue abrir uma janela durante a atualização das miniaturas das poses.

## [3.3.4] - 2026-12-17

- Já pode selecionar uma pose movida ou copiada para fora do grupo original sem abrir outro submenu. Como antes, abra o menu do grupo que pretende fixar com «Ignorar altura da cabeça».
- Descontinuámos as integrações com outros produtos e removemos «Integrações com outros produtos» do menu do Unity.
- Se faltar a animação de uma pose padrão, já pode restaurar a referência em «Verificar configurações».

## [3.3.3] - 2026-12-14

- Reduzimos os bloqueios do Unity ao guardar ou alterar definições em cenas com muitos ficheiros gerados anteriormente. O pré-cálculo evita repetir tarefas quando os dados não mudaram.
- Corrigimos a perda de imagens de poses ao duplicar um avatar ou quando falha uma captura. As poses desativadas já não substituem outras imagens. Se a gravação falhar, os dados são gerados de novo na compilação seguinte.
- Os conflitos de substituição do Modular Avatar e a ferramenta incompatível Kawaii Sitting são detetados antecipadamente. Um aviso assinala diferenças nos tipos de parâmetros e apresenta um botão para corrigir as definições suportadas. PS036 mostra os códigos de erro e as causas fornecidos pelo NDMF.

## [3.3.2] - 2026-12-04

- Corrigidos o bloqueio automático da cabeça ao virar de lado e a posição no menu das poses com nomes alterados ou repetidos. Melhorados os avisos de importação e a limpeza após a instalação.

## [3.3.1] - 2026-12-01

- A verificação das definições permite desativar o Auto-Footsteps ou iniciar o pré-cálculo. Antes da compilação, assinala referências em falta no avatar e nos menus, problemas ao configurar o movimento de virar de lado e erros de compilação. A ferramenta externa é identificada quando a origem do erro é conhecida.

## [3.3.0] - 2026-11-30

- Editar o menu radial e criar pastas

- Pode colocar o mesmo item em vários menus. Ao arrastar a última cópia para o lixo, a função correspondente é desativada. Volte a ativá-la no separador de funções para repor o item.

## [3.2.1] - 2026-11-25

- Foi removido o alinhamento automático da orientação da pose lateral ao gerar movimentos para virar deitado, preservando a orientação definida na animação original. Atualize os pré-cálculos existentes.

- Altura pés 8 → 0 bit, Altura chão 8 → 0 bit, Virar 10 → 1 bit. Cada cliente calcula a inclinação da cabeça. Só é sincronizado o estado efetivo da função de virar de lado. Desbloquear o pescoço repõe a definição original.

- Corrigido um problema em que, ao ativar «Manter cabeça visível no Modo foto», os interruptores do menu que o avatar já trazia deixavam de funcionar e as expressões faciais alteradas por gestos das mãos não voltavam ao normal. Ocorria em avatares com Write Defaults ativado.
- Corrigido um problema em que apenas adicionar a ferramenta de poses podia fazer com que os interruptores do menu que o avatar já trazia deixassem de funcionar ou que as expressões faciais não voltassem ao normal. Ocorria em avatares que misturam Write Defaults ativado e desativado.

## [3.2.0] - 2026-11-22

### Adicionado

- Inspector, comandos de edição, diálogos de instalação, nomes de poses padrão e menus VRChat gerados em 30 idiomas.
- Idioma unificado entre Inspector e menu no jogo. Inicialmente utiliza o idioma do computador e partilha a última escolha com outros projetos do mesmo utilizador.
- README, histórico e manual offline abertos no idioma escolhido.
- Nomes das 128 poses padrão e descrições de todas as funções alinhados com a terminologia existente.

### Alterações

- Quando não é possível gerar as poses devido a um erro de compilação (PS050), a mensagem indica agora a ferramenta em que o erro ocorre. Os erros também são apresentados logo após reiniciar o Unity e quando a vista da Console está filtrada.
- A atualização do pré-cálculo demora menos tempo. Quanto mais poses usarem «Virar», maior é o efeito.
- Quando a descrição de uma função em japonês ou chinês muda de linha, nenhuma linha começa já com um ponto ou uma vírgula.
- Quando não é possível atualizar as miniaturas das poses devido a um erro de outra ferramenta (PS036), a mensagem indica agora a ferramenta em que o erro ocorre e apresenta o conteúdo do erro.
- Corrigido um problema em que um pré-cálculo já atualizado podia pedir nova atualização sempre que o Unity era reiniciado. Ocorria com "Usar poses originais em pé, agachado e de bruços" ativado num avatar com o seu próprio Controller na camada Base.
- Corrigidas as roupas e os cabelos ligados com MA Merge Armature que permaneciam na posição original durante a edição ou pré-visualização de poses. Agora acompanham a pose da pré-visualização, preservando as definições e a colocação do avatar original.
- Corrigido um problema em que, em avatares com a escala geral alterada ou que usam MA Floor Adjuster, a posição da cabeça ficava deslocada em poses de costas e semelhantes, podendo as pernas ficar totalmente esticadas no VRChat. O mesmo acontecia com poses alteradas no ajuste de animação e com algumas poses próprias.
- Corrigido um problema em que, em projetos com uma versão do Modular Avatar anterior à 1.17.0, os scripts do Unisaki Posing System originavam um erro de compilação (CS1061) e as ferramentas de pose deixavam de poder ser usadas.
- Corrigido um problema em que, quando não era possível medir a posição da cabeça numa pose que usa Virar, aparecia «Não foi possível medir o deslocamento RootT para centrar a cabeça ao virar» e o pré-cálculo ou a compilação do avatar parava. Agora essas poses continuam sem correção da posição da cabeça e é apresentado um aviso na Console.
- Corrigido um problema em que, ao levantar-se logo depois de se virar com um salto estando deitado, antes de aterrar, o avatar ficava na pose deitada embora estivesse em pé. Só voltava ao normal quando se deitava de novo. Se usa pré-cálculo, prima «Atualizar pré-cálculo».
- Corrigido um problema em que, ao sentar-se apenas alguns segundos numa cadeira ou assento semelhante de um mundo e levantar-se, as pernas deixavam de ficar na forma da pose e só voltavam ao normal quando mudava de pose. Também foi corrigido o ponto de vista que, no desktop, deixava de corresponder à pose depois de se levantar de uma cadeira.
- Corrigido um problema em que premir «Restaurar avatar para T-pose» repunha nos valores do modelo original também as proporções ajustadas com a escala ou a posição dos ossos, e até a posição, a rotação e a escala do próprio avatar. Agora as proporções e a colocação mantêm-se; apenas a pose é reposta.

### Compatibilidade

- Mantidas definições existentes, nomes próprios, referências a recursos, identificadores de parâmetros e armazenamento da licença.
- As versões necessárias indicadas foram ajustadas às versões cujo funcionamento foi confirmado. São necessários Modular Avatar 1.16.2 ou posterior e NDMF 1.14.8 ou posterior. Se usa versões mais antigas, atualize-as em conjunto no ALCOM / VCC.

## [3.1.4] - 2026-11-11

- Corrigido o problema em que as animações específicas do avatar atribuídas a agachar e deitar de bruços não eram aplicadas, sendo usadas as poses padrão de VRChat. A correção abrange a importação automática e as atribuições manuais.
- Corrigidos os cabelos, óculos e outros elementos ligados com MA Bone Proxy que permaneciam na posição original durante a edição ou pré-visualização de poses. Agora acompanham a pose da pré-visualização, preservando as definições e a colocação do avatar original.
- Corrigida a falha da correção de pose baseada na posição do ponto de vista ao captar imagens de poses como «仰向け寝_お疲れ». As imagens usam uma animação que inclui as correções de pose e do chão aplicadas durante a compilação.

Em ALCOM / VCC, atualize Unisaki Posing System para 3.1.4. Pode continuar a usar Kawaii Posing 3.1.2 e Cool Posing 1.1.0 sem alterações. Se usava pré-cálculo, prima «Atualizar pré-cálculo» após a atualização, guarde a cena e volte a compilar e enviar o avatar.

## [3.1.3] - 2026-11-09

- «Atualizar miniaturas das poses» e o pré-cálculo num avatar duplicado já não eliminam as imagens das poses do avatar original.
- Corrigida a indicação «Configurações alteradas» após apenas voltar a captar as imagens, quando o pré-cálculo tinha sido executado antes de guardar a cena pela primeira vez ou no modo de edição de Prefab.
- Corrigido o problema em que o pré-cálculo podia parar a meio se restassem dados de poses de um pré-cálculo anterior.
- A abertura da lista ficou mais leve quando ainda não existem imagens das poses. Também foi revista a espera que bloqueava o Unity até terminar a obtenção de informações dos pacotes no início do pré-cálculo ou da compilação.
- As definições de edição das ferramentas de poses desativadas dentro do avatar também são agora removidas nas compilações PC e Android.
- «Pedir ajuda sobre este erro» pode incluir no rascunho os números de diagnóstico e outras informações mais adiante na Console, mesmo quando os primeiros erros não permitem identificar a causa. Se ocorrer um erro nas definições de clips de «Virar», o rascunho inclui também os pontos a verificar.

Em ALCOM / VCC, atualize Unisaki Posing System para 3.1.3. Pode continuar a usar Kawaii Posing 3.1.2 e Cool Posing 1.1.0 sem alterações. Como estes produtos indicam uma versão anterior do sistema comum, poderá surgir uma confirmação de conflito durante a atualização. Se usava pré-cálculo, prima «Atualizar pré-cálculo» após a atualização, guarde a cena e volte a compilar e enviar o avatar.

## [3.1.2] - 2026-11-09

- Corrigido o rosto que continuava para cima após levantar da posição de bruços com a redução de deformação por cabeça ativa.
- Fixação da cabeça disponível em «Definições → Fixação automática da cabeça de costas» no menu EX mesmo sem Altura pés. Entradas desaparecidas em 3.1.0 ou 3.1.1 regressam após atualização e compilação.
- Atualizar pré-cálculo funciona também com o objeto principal do avatar desativado.
- Corrigida falha ocasional de geração após atualizar se restava um Controller comum antigo em Assets. Alterações pessoais do Controller são mantidas.
- Se a ferramenta ou um ascendente desativado impedir o Animator comum, o nome é mostrado e Verificar configurações permite selecionar o objeto.
- Nos detalhes do pré-cálculo pode consultar os elementos diferentes do último registo quando houver alterações.
- Ao parar por erro de script (PS050), mostra até 5 erros originais do Unity. A consulta ao suporte abre um rascunho verificável/editável com versões do Unity e ferramentas e número do erro, que pode enviar.

Se usava pré-cálculo, atualize-o após a instalação, guarde a cena e compile e carregue novamente o avatar.

## [3.1.1] - 2026-11-08

- Altura chão e Virar ativados aparecem nas Definições do menu EX mesmo com Espelhar desligado.
- Movimentos corretos de Virar conservados para Pernas esticadas, Relaxado e Um joelho levantado após ordenação, eliminação ou renomeação antiga, incluindo Unpack completo se a origem for identificável. Mantidas poses próprias, Virar desativado intencionalmente e animações laterais substituídas.
- Corrigidas posição de bruços breve ao selecionar avatar e posição de costas breve ao saltar com apenas bruços selecionados. O salto é desativável em Funções → Funções práticas → Trocar poses deitadas pulando, ativo inicialmente.
- Referências recuperáveis perdidas do Animator Controller comum geram aviso e reconstrução pelas definições. Referências partilhadas entre avatares mantêm-se.
- Erros de compilação param o processo logo no início, indicando a causa. A limpeza automática espera enquanto os scripts impedem verificar referências.
- Prefab oficial preferido mesmo havendo outro com o mesmo nome; diferenças só de fim de linha no Controller não impedem pré-cálculo.
- Write Defaults dos níveis FX adicionados, como Altura chão, seguem o avatar.

Se usava pré-cálculo, atualize-o na ferramenta da cena após instalar, guarde e compile/carregue novamente o avatar.

## [3.1.0] - 2026-11-07

- Ajuste automático IK conforme proporções em poses compatíveis, correções específicas e prevenção da flexão inversa dos joelhos.
- Modo foto com posição/direção e sincronização e cabeça visível opcionais.
- Altura chão move todo o corpo até 3m acima/abaixo, separadamente dos pés.
- Respiração, supressão do balanço padrão e correção de deformação pela direção do pescoço.
- Funções e consumo no Inspector, pesquisa, vários clips, ordem e pré-visualização na Scene.
- Mudança desktop em pé/agachado/sentado acelerada.
- Avisos de pré-cálculo, deslocação no Inspector e pausas de limpeza melhorados.
- Corrigidos aviso falso e regeneração ao enviar com importação automática e pré-cálculo inalterado. Resultados aplicados ao avatar gerado sem mudar a importação original.
- Virar pela inclinação da cabeça e movimentos compatíveis por pose.
- Melhorados transferência de predefinições antigas, movimentos próprios e recursos gerados.

## [3.1.0-beta.2] - Beta aberto (2026-11-05)

- Comprimento fixo e diferenças de altura (Y) e profundidade (Z) entre Head e Viewpoint como referências IK.
- Avisos também à esquerda dos nomes na Hierarchy: pré-cálculo ausente/alterado e avisos de importação ou predefinições.
- Corrigidas pausas longas ao abrir cenas quando a limpeza lia Controllers gerados de outras cenas.
- Corrigida perda de histórico ao mudar poses ou funções. Agora avisa alterações posteriores ao pré-cálculo, em vez de execução ausente, também na Hierarchy.
- Comparações partilhadas entre Inspector/Hierarchy para reduzir deslocação pesada sem alterações. A compilação continua a comparar sempre.

## [3.1.0-beta.1] - Beta aberto (2026-11-04)

- Mudança normal desktop com uma avaliação para compilação/pré-cálculo; VR e exceções mantêm o percurso anterior.
- Pré-cálculos alpha.3 ou anteriores reconhecidos como por atualizar.
- Vista conservada ao mudar Altura chão no Modo foto e restaurada à última altura no fim.

- Importação automática apenas deteta na geração, sem adicionar/alterar atribuições manuais na compilação ou pré-cálculo.
- Regeneração acompanha ativação automática, alterações de Base e remoção manual, preservando atribuições partilhadas e restaurando movimentos padrão em vez dos antigos importados.
- Controllers em um ficheiro por avatar e GUID de cena; referências partilhadas por duplicação, outra cena ou Prefab separadas antes de atualizar.
- Recursos temporários NDMF usados no build sem aumentar ficheiros de edição gerados.
- Verificação ao abrir/guardar cenas: protege edições não guardadas, Undo/Redo e referências externas; só ficheiros sem uso de propriedade certa vão para a reciclagem.
- Rotação, animação de ajuste e posição de reprodução aplicadas à importação; rotação, RootT/RootQ e Humanoid unificados com poses normais.
- Ajustes BlendTree aninhados duplicados para o destino, mantendo movimento fonte e mistura de caminhada.
- Reprodução só em pé convertida em pose estática à frequência original, sem parar a caminhada.

## [3.1.0-alpha.2] - Teste fechado (2026-10-26)

### Correções e alterações

- Modo foto e Altura chão aplicados também a movimentos padrão/próprios sem seleção.
- Altura chão ampliada a 3m acima/abaixo: 50% original e inicial, 0% 3m abaixo, 100% 3m acima.
- Corrigida alteração do BlendTree fonte ao substituir só em pé.
- Correção manual em poses sem IK, sem avisos de geração desnecessários.
- Corrigidas misturas de rascunhos homónimos e mudanças de movimento ignoradas no mesmo recurso.
- Corrigido número de pose inicial desativada que selecionava outra.
- Explicação em vez de exceção perante AnimatorOverrideController não suportado.
- Virar desativado explicitamente mantido nos predefinições antigas.
- Ícones mais legíveis no tema claro.

Continuam as verificações da vista e de movimentos padrão substituídos no cliente VRChat.

## [3.1.0-alpha.1] - Antes de publicar

### Adicionado

- Ativação por função e consumo de ExpressionParameters.
- Modo foto com avanço e rotação do avatar.
- Sincronização opcional: 0 bit local, 16 bit sincronizados.
- Cabeça própria visível no Modo foto opcional.
- Altura chão move corpo e cabeça 3m acima/abaixo: 50% original/inicial, 0% 3m abaixo, 100% 3m acima.
- Virar por cabeça e animações por pose.
- Respiração Fraco, Médio, Forte, Rápido e Personalizado.
- Movimento e menu de respiração separados: 0 bit movimento, 1 bit ativação sincronizada.
- Supressão do balanço normal do VRChat.
- Correção de deformação por direção do pescoço.
- IK automática conforme corpo nas poses compatíveis, global ou por pose.
- Incorporar IK aos ajustes guarda resultado em animação.
- Correção específica, prevenção de flexão inversa e ângulo mínimo dos joelhos.
- Pré-visualização simples na Scene.
- Separadores por categoria, pesquisa transversal, vários clips e ordem de destino.
- Histórico do produto e sistema no Inspector.

### Alterações

- Predefinições mais rápidas ao adicionar ferramenta e abrir lista.
- Lista atualizada após adicionar, editar ou eliminar.
- Inspector em 3 separadores: Funções, Poses, Configuração do avatar.
- Descrições, ícones e abertura de detalhes uniformes.
- Respiração nas funções e predefinições no fim da configuração.
- Movimentos próprios separados da importação automática original.
- Menos animações duplicadas para Altura pés.
- Atualização de imagens com botão e confirmação.
- Avisos reunidos em Verificar configurações.
- Novos Prefabs 8bit retirados em favor do normal configurável, mantendo referências.
- SDK mínimo 3.10.4.

### Correções

- Modo foto e chão também corrigem movimentos sem pose selecionada.
- BlendTree fonte preservado ao substituir só em pé.
- Ajustes manuais sem IK válida e avisos IK desnecessários suprimidos.
- Corrigidas misturas entre poses homónimas e movimentos substituídos no mesmo recurso não regenerados.
- Número de pose inicial desativada reutilizado não provoca seleção errada.
- Aviso em vez de exceção com AnimatorOverrideController não suportado na importação original.
- Virar explicitamente desligado mantido nas predefinições antigas.
- Fundo dos ícones melhorado para tema claro.

- Ícones de Virar, Altura chão e Modo foto ausentes ao adicionar corrigidos.
- Perda de Virar com predefinições antigas corrigida.
- Edição de nome já não passa para outra pose ao abrir detalhes.
- Detalhes fechados ao ordenar e Undo/Redo corrigidos.
- Avatar original sobreposto e posição adicionada duas vezes na pré-visualização corrigidos.
- Erros de pré-visualização com componentes ausentes corrigidos.
- Diferenças IK de orientação/posição por eixos e escalas dos ossos corrigidas.
- Avisos e pré-cálculo atualizados após alterações.
- Pré-cálculo antigo não reutilizado após alterações IK.
- Erros de compilação de funções adicionais em certas configurações corrigidos.

## [3.0.16] - 2026-09-14
- NDMF mínimo atualizado a 1.14.0 devido à API `VirtualAnimatorController.SetParameter`.

## [3.0.15] - 2026-09-13
- Corrigidas grandes alterações de posição e joelhos ao alternar fixação do pescoço de costas em avatares com escala Hips alterada e FloorAdjuster.

## [3.0.14] - 2026-09-09
- Corrigida ausência de Sem gestos a partir da segunda ferramenta no mesmo avatar.
- Corrigido regresso de USSPS_Locomotion a Standing apesar de poses como SleepDown.
- Altura e X/Z com FloorAdjuster corrigidos, incluindo ordem das versões MA e AAO.
- PosingSystem_Locomotion padrão restaurado automaticamente se o AnimatorController de Generated for eliminado.
- Erro ao eliminar todas as poses em pé corrigido.
- Predefinições ordenadas por nome do avatar.

## [3.0.13] - 2026-09-04
- Corrigida autotransição em pé que tornava instável o regresso logo após começar a agachar em VR.

## [3.0.12] - 2026-09-04
- Corrigida falsa deteção de alterações ao compilar sem pré-cálculo com NDMF.
- `AddAssetToSameFile` ao adicionar recursos gerados a AnimatorController temporário NDMF corrigido.

## [3.0.11] - 2026-08-31
- Falha por Scene inválida do avatar de pré-cálculo com NDMF 1.14.7 ou posterior corrigida.
- `MissingReferenceException` ao mostrar erro com LocalizationAsset destruído corrigida.

## [3.0.10] - 2026-08-29
- Recursos reais de predefinições carregados apenas ao abrir seleção e cache reutilizada se o índice GUID não mudar.
- Ícones Hierarchy reavaliados apenas em alterações e pesquisa de menus em cache comum. Reduzidas pausas periódicas em cenas com muitas ferramentas.
- `ArgumentException` por parâmetros duplicados no pré-cálculo de várias ferramentas no mesmo avatar corrigida.

## [3.0.9] - 2026-08-26
- NullReferenceException evitada se não se obtiver VRCAvatarDescriptor de PosingSystem, indicando os registos necessários.
- `Avatar is null` por reutilizar pré-visualização de Avatar temporário criado/eliminado por NDMF em builds ou pré-cálculos posteriores corrigido. Conversão separada da cache e colisões de nomes temporários entre pré-visualizações evitadas.
- Referência da pré-visualização 「可愛いポーズ」 não guardada e acumulação de avatares ocultos corrigidas. Pré-visualizações excluídas da gravação da cena e antigas recuperadas ao abrir cena, entrar em Play ou recarregar scripts.

## [3.0.8] - 2026-08-18
- Unity Assertion e risco de dados inválidos em nova correção de altura por FloorAdjuster e semelhantes corrigidos.
- Medição protegida contra interferência no avatar original e AnimationMode de outras ferramentas.

## [3.0.7] - 2026-08-12
- Vista deslocada e joelhos anormais de costas com ferramentas de altura, como FloorAdjuster, corrigidos.
- Erro de PosingSystem fora do avatar corrigido (obrigado a PancakeTorto1se).
- Continuação após falha de envio e erros resultantes corrigidos.
- Falsas alterações logo após pré-cálculo corrigidas.
- Importação automática de locomoção melhorada.
- Avisos para certos rigs especiais adicionados.
- Confirmação e espelhamento de valores na janela de ajuste adicionados (obrigado a kraihd).
- Orientações para erros de outras ferramentas e verificações dos pontos problemáticos adicionadas.

## [3.0.6] - 2026-03-17
- Poses deformadas em alguns avatares com controlo próprio corrigidas.

## [3.0.5] - 2026-01-31
- Encerramento inesperado do Unity com certos ExpressionMenus corrigido.
- Problemas do Prefab de integração ごろ寝EX corrigidos (obrigado a あずき).
- Rotação errada na fusão de animações de ajuste corrigida.

## [3.0.4] - 2026-01-11
- Comportamento de avatares em Prefabs parcialmente melhorado.
- Remoção de licença adicionada.
- Problemas do pescoço em muitas poses corrigidos.
- Abertura do Inspector ligeiramente aliviada.
- Ícones gerados também no pré-cálculo e texto de atualização alterado.
- Avisos ocultos sem pré-cálculo anterior, visto muitos utilizadores não parecerem usá-lo.
- Recursos desnecessários removidos.
- Dedos impossíveis de ajustar corrigidos.

## [3.0.3] - 2026-01-04
- Aplicação de predefinição diferente da escolhida corrigida (obrigado a あずき).

## [3.0.2] - 2026-01-02
- Tema escuro suportado.
- Poses deformadas após rotação no ajuste corrigidas.
- Ícones redimensionados/comprimidos e opção ainda menor adicionada.
- Integração de rastreamento e importação automática retiradas em 3.0.0 restauradas.

## [3.0.1] - 2025-12-29
- Configuração de movimentos padrão corrigida.
- Posturas que se deformavam sozinhas corrigidas.

## [3.0.0] - 2025-12-28
- Pré-cálculo adicionado.
- Ajuste de animação adicionado.
- Predefinições adicionadas.

## [2.2.5] - 2025-05-08
- Compatibilidade com certos sistemas corrigida.

## [2.2.4] - 2025-04-04
- Poses que não mudavam com certos avatares e ModularAvatar corrigidas.

## [2.2.3] - 2025-03-13
- Movimentos estranhos de avatares, como salto de 森羅, corrigidos.
- Valor inicial de Sem gestos incorreto em certos casos corrigido.

## [2.2.2] - 2025-03-06
- Erros em certos ambientes corrigidos.

## [2.2.1] - 2025-02-05
- Falha do Unity corrigida.
- Versão no nome da ferramenta em NDMF Console adicionada.

## [2.2.0] - 2025-02-02
- Sem gestos para usar mãos da animação adicionado.

## [2.1.6] - 2025-02-02
- Poses deformadas com certas ferramentas corrigidas.
- Erros dependentes das opções corrigidos.

## [2.1.5] - 2024-12-10
- Conflitos com certos sistemas resolvidos.
- Botão para remover Unitypackage adicionado.

## [2.1.4] - 2024-12-08
- Erros em certos avatares corrigidos.
- Fixação dos pés inutilizável por conflitos corrigida.
- Posturas a regressar ao padrão VRC no desktop corrigidas.

## [2.1.3] - 2024-12-01
- Mudança impossível com VRMode de tipo errado em avatares/sistemas corrigida.
- Conflitos de tipos de parâmetros mostrados em NDMF-Console.

## [2.1.2] - 2024-12-01
- Explicação em NDMF-Console quando erros externos causam erro no sistema durante compilação.
- Falhas de compilação em certos avatares corrigidas.
- Comportamento após carregar avatar melhorado.
- Processamento original de locomoção removido por impedir funcionamento em certos avatares.

## [2.1.1] - 2024-11-20
- Problemas MergeAnimator de PosingOverride corrigidos.

## [2.1.0] - 2024-11-20
- Pés/anca enterrados no desktop corrigidos para todas as poses.
- Mudança independente da altura da cabeça adicionada.
- Modo sem ícones para Quest adicionado.
- Avisos de problemas no avatar adicionados.
- Conflitos com AFK e bloqueios de braços de outras ferramentas resolvidos.
- Fixação automática do pescoço de costas adicionada.

## [2.0.0] - 2024-11-12
- Versão VPM/VCC lançada.
- Nome da ferramenta em erros alterado #1.
- Termos adicionados #5.
