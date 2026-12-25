# Combate

Hordas de monstros atacam o jogador e a nave. Elas não têm hora marcada: vêm quando a barra de alerta enche, e o radar sempre avisa antes. Veja [A nave](../Nave/README.md). A força da horda é 1, mais uma para cada decolagem e mais uma para cada horda já vencida no mesmo lugar. A cada 5 pontos de força vem um chefe.

![Os inimigos](1-enemies.png)

Se o jogador estiver longe, a onda ataca a base, e as torres precisam aguentar. À noite as ondas são mais fortes. A partir da onda 4 aparecem inimigos alfa: vermelhos, maiores e com mais recompensa.

![Um ninho](7-nest.png)

No mapa também há ninhos, naves destruídas com um líder alfa e grupos soltos, mais fortes nas regiões mais perigosas. Um lugar limpo fica vazio por 2 dias do jogo. Cada morte dá experiência e conta para as missões, e o jogo salvo guarda vida, armas, munição e onda.

## Teclas

| Tecla | Ação |
| --- | --- |
| Botão esquerdo | Atira (sobre uma máquina, abre a máquina) |
| Botão direito | Atira sempre |
| 1 a 7, ou a roda do mouse | Troca de arma |
| Espaço | Esquiva: durante ela, nada machuca |
| R | Troca 1 munição do inventário por 25% dos tiros da arma |
| N | Chama a próxima horda agora |

## Armas

| Arma | Como é | Quando chega |
| --- | --- | --- |
| Pulsar | Pistola de plasma, sem limite de tiros | Início |
| Serra Carniceira | Corta de perto, sem limite | Início |
| Trituradora | Escopeta de 9 chumbos | Início |
| Retalhadora | Metralhadora | Onda 1 |
| Estouro | Granadas que quicam e explodem | Onda 2 |
| Fornalha | Lança-chamas, o alvo continua queimando | Onda 3 |
| Lança Nebular | Raio que atravessa todos na linha | Onda 4 |

![Trituradora](2-grinder.png)

## Inimigos

| Inimigo | O que faz | A partir da onda |
| --- | --- | --- |
| Rastejador | Rápido e fraco, em bando | 1 |
| Larva | Minúscula, nasce da Matriarca | 2 |
| Saltador | Pula em cima do jogador | 2 |
| Cuspidor | Joga ácido de longe; sem a bolsa, só morde | 3 |
| Ferrão | Voa por cima de tudo e atira ferrões | 3 |
| Inchado | Explode em ácido e machuca todos em volta, até os outros monstros | 4 |
| Brutamontes | Armadura que cai aos pedaços e soco no chão | 5 |
| Matriarca | Dá à luz larvas, e solta mais ao morrer | 6 |
| Ninho | Só no mapa: não anda, e solta rastejadores sem parar até ser destruído | |
| Devorador | Chefe: soco, chuva de ácido, salto e reforços | 5, 10, 15... |

![O fim do chefe](5-boss.png)

Todos perdem partes do corpo enquanto apanham e se despedaçam ao morrer. Fogo e choque deixam os pedaços carbonizados.

## Para quem programa

- `HealthService` dá vida a qualquer objeto, e `CombatService` tem tiro, explosão e busca de inimigos.
- `EnemyModel.All`, `WeaponModel.All` e `WaveService` guardam os números do jogo.
- Os modelos saem de `Tools/Models/build_combat.py`, os sons de `Tools/Audio/build_sounds.py` e os ícones de `Tools/UI/build_combat_icons.py`.
- `RoamService` põe os inimigos nos pontos do mapa, e `CombatProgress` cuida da experiência, das missões e do jogo salvo.
- As imagens desta página são do teste `CombatSceneTests`.
