# A nave

A nave é a base do jogador. As máquinas ficam no convés e viajam com ela.

## Uma viagem

1. **Pousado:** explore, colete e traga combustível. A barra de alerta sobe devagar.
2. **Radar:** com o alerta cheio, uma horda aparece no radar. Há 45 segundos (60 na primeira) para se preparar ou ligar os motores.
3. **Motores:** levam 40 segundos para aquecer, e o barulho chama uma horda. A nave só sai com o jogador no convés.
4. **Órbita:** ninguém ataca. É a hora de construir, reparar e escolher onde pousar.

O painel da nave fica na frente do convés e abre com a tecla E.

## Alerta

| O que aumenta | Quanto |
| --- | --- |
| Tempo no lugar | Enche em 8 minutos (13 no primeiro pouso) |
| Perigo da região | +20% para cada ponto |
| Noite | +25% |
| Broca trabalhando | Cerca de 3% por minuto e meio, cada uma |
| Tiros e explosões | Um pouco cada um. A serra é silenciosa |

Depois de uma horda o alerta volta para 30%, e a próxima é mais forte. Em outro lugar ele começa do zero.

## Limites

- O convés tem 13 x 9 espaços, e até 4 torres.
- Fora da nave só dá para construir brocas, cabos, tubos e minas. Na decolagem eles voltam para o inventário.
- Se o reator for destruído o jogo continua, mas a nave só decola depois do reparo.

## Para quem programa

- `ShipService` cuida da nave, do voo e do jogo salvo. `ShipScreen` é o painel.
- `AlertService` decide quando a horda vem, e `WaveService` cria os inimigos.
- `WorldMap.FindLanding` acha um lugar plano em cada região.
- Os modelos saem de `Tools/Models/build_world.py`: `Deck`, `Cockpit`, `Thrusters`, `Reactor` e `ShipConsole`.
