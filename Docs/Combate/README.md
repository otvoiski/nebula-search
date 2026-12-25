# Combate

Ondas de monstros atacam o jogador e a base. A primeira chega 90 segundos depois do início, e as outras 60 segundos depois da anterior. A cada 5 ondas vem um chefe.

![Os inimigos](1-enemies.png)

## Teclas

| Tecla | Ação |
| --- | --- |
| Botão esquerdo | Atira (sobre uma máquina, abre a máquina) |
| Botão direito | Atira sempre |
| 1 a 7, ou a roda do mouse | Troca de arma |
| Espaço | Esquiva: durante ela, nada machuca |
| R | Troca 1 munição do inventário por 25% dos tiros da arma |
| N | Chama a próxima onda agora |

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
| Devorador | Chefe: soco, chuva de ácido, salto e reforços | 5, 10, 15... |

Todos perdem partes do corpo enquanto apanham e se despedaçam ao morrer. Fogo e choque deixam os pedaços carbonizados.

## Para quem programa

- `HealthService` dá vida a qualquer objeto, e `CombatService` tem tiro, explosão e busca de inimigos.
- `EnemyModel.All`, `WeaponModel.All` e `WaveService` guardam os números do jogo.
- Os modelos saem de `Tools/Models/build_combat.py`, os sons de `Tools/Audio/build_sounds.py` e os ícones de `Tools/UI/build_combat_icons.py`.
- As imagens desta página são do teste `CombatSceneTests.BigFight`.
