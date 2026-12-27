"""
Every item that build_items_data.py writes: names, costs, energy, recipes and defenses.

Materials are written as "Iron 3, Cable 2". Power is the energy of one second of work,
or of one attack for the defenses.
"""

GENERATOR, MACHINE, WIRE, GAS, TRANSPORT, STORAGE, DEFENSE = range(7)

BULLET, LASER, ELECTRIC, FIRE, ROCKET = range(5)

# title: category, names, descriptions, cost, and what isn't the default
ITEMS = {
    # Generators
    "Coal Generator": dict(
        old="Generator/Coal Generator", category=GENERATOR, pt="Gerador a carvão",
        pt_text="Queima carvão e faz energia. Simples e barato, bom para começar.",
        en_text="Burns coal to make energy. Simple and cheap, good to start with.",
        cost="Copper 3, Cable 3, EletronicParts 2", buffer=500, power=32, time=20, inputs="Coal 1", health=150),
    "Solar Panel": dict(
        category=GENERATOR, pt="Painel solar",
        pt_text="Energia de graça com a luz do sol. É pouca, mas não gasta nada.",
        en_text="Free energy from the light of the sun. It isn't much, but it spends nothing.",
        cost="Glass 4, Silicon 2, Cable 2", buffer=100, power=10, sun=1, health=60),
    "Biomass Generator": dict(
        category=GENERATOR, pt="Gerador de biomassa",
        pt_text="Derrete restos dos inimigos e transforma em energia. Nojento, mas funciona.",
        en_text="Melts what is left of the enemies into energy. Disgusting, but it works.",
        cost="Iron 6, Pipe 4, EletronicParts 3", buffer=600, power=40, time=15, inputs="Biomass 1", health=150),
    "Hydrogen Generator": dict(
        category=GENERATOR, pt="Gerador a hidrogênio",
        pt_text="Queima hidrogênio com oxigênio, que chegam por tubo de gás. O que sobra é água.",
        en_text="Burns hydrogen with oxygen, that arrive by gas pipes. What is left is water.",
        cost="Steel 4, Pipe 6, EletronicParts 4", buffer=800, power=60, time=10, inputs="Hydrogen 10, Oxygen 5", outputs="Water 10",
        capacity=60, health=160, explosion=2.5),
    "Crystal Core": dict(
        category=GENERATOR, pt="Núcleo de cristal",
        pt_text="Tira energia dos cristais da nebulosa. Um cristal dura bastante.",
        en_text="Takes energy from the nebula crystals. One crystal lasts long.",
        cost="Titanium 6, Circuit 4, Glass 6, Gold 4", buffer=2000, power=140, time=40, inputs="NebulaCrystal 1", health=250, explosion=3),
    "Nuclear Reactor": dict(
        category=GENERATOR, pt="Reator nuclear",
        pt_text="Muita energia com combustível nuclear e água. Se for destruído, a explosão é enorme.",
        en_text="A lot of energy with nuclear fuel and water. If it's destroyed, the explosion is huge.",
        cost="Concrete 20, Steel 12, Circuit 6, Titanium 6", buffer=5000, power=320, time=60, inputs="NuclearFuel 1, Water 20",
        capacity=60, health=500, explosion=7),

    # Machines
    "Mining Drill": dict(
        category=MACHINE, pt="Broca mineradora",
        pt_text="Cava o minério escolhido em qualquer lugar. Rende muito mais perto de um depósito dele.",
        en_text="Digs the chosen ore anywhere. It makes much more close to a deposit of it.",
        cost="Iron 6, Cable 2, EletronicParts 2", buffer=200, power=12, capacity=30, mines=1, health=140,
        recipes=[(6, "", "Stone 2"), (10, "", "Coal 1"), (10, "", "Copper 1"), (10, "", "Iron 1"), (12, "", "Sulfur 1"),
                 (30, "", "Gold 1"), (30, "", "Titanium 1"), (40, "", "Uranium 1")]),
    "Water Extractor": dict(
        category=MACHINE, pt="Extrator de água",
        pt_text="Tira água do solo, ou derrete gelo para render bem mais.",
        en_text="Takes water from the ground, or melts ice to make much more.",
        cost="Iron 4, Pipe 3, Cable 2", buffer=150, power=8, capacity=100,
        recipes=[(5, "", "Water 10"), (4, "Ice 1", "Water 40")]),
    "Electrolyte": dict(
        old="Machine/Electrolyte", category=MACHINE, pt="Eletrolisador",
        pt_text="Separa a água em hidrogênio e oxigênio.",
        en_text="Splits the water into hydrogen and oxygen.",
        cost="Copper 3, EletronicParts 2, Cable 3", buffer=250, power=16, time=10, inputs="Water 20", outputs="Hydrogen 20, Oxygen 10",
        capacity=100),
    "Air Collector": dict(
        category=MACHINE, pt="Coletor de ar",
        pt_text="Filtra a nebulosa e guarda o gás escolhido.",
        en_text="Filters the nebula and keeps the chosen gas.",
        cost="Iron 5, Copper 3, Pipe 3", buffer=200, power=12, capacity=100,
        recipes=[(5, "", "Carbon 10"), (5, "", "Oxygen 8"), (5, "", "Hydrogen 8")]),
    "Furnace": dict(
        category=MACHINE, pt="Fornalha",
        pt_text="Derrete minérios: aço, vidro, silício, e carvão de madeira.",
        en_text="Melts ores: steel, glass, silicon, and coal from wood.",
        cost="Stone 8, Iron 2, Copper 2", buffer=250, power=16,
        recipes=[(8, "Iron 2, Coal 1", "Steel 1"), (5, "Sand 2", "Glass 1"), (8, "Sand 3, Coal 1", "Silicon 1"), (5, "Wood 2", "Coal 2")]),
    "Crusher": dict(
        category=MACHINE, pt="Triturador",
        pt_text="Quebra pedra em areia e sucata em metais. Às vezes sai ouro.",
        en_text="Breaks stone into sand and scrap into metals. Sometimes there is gold.",
        cost="Iron 8, Cable 2, EletronicParts 1", buffer=250, power=16,
        recipes=[(4, "Stone 1", "Sand 2"), (6, "Scrap 2", "Iron 2, Copper 1"), (12, "Stone 6", "Gold 1, Sand 4"),
                 (10, "Scrap 3", "EletronicParts 1, Steel 1")]),
    "Assembler": dict(
        category=MACHINE, pt="Montadora",
        pt_text="Um braço robótico monta cabos, canos e peças eletrônicas.",
        en_text="A robotic arm builds cables, pipes and electronic parts.",
        cost="Iron 6, Copper 4, EletronicParts 3", buffer=250, power=16,
        recipes=[(4, "Copper 1", "Cable 3"), (4, "Iron 1", "Pipe 2"), (8, "Silicon 1, Cable 2", "EletronicParts 2")]),
    "Concrete Mixer": dict(
        category=MACHINE, pt="Betoneira",
        pt_text="Mistura pedra, areia e água para fazer concreto.",
        en_text="Mixes stone, sand and water to make concrete.",
        cost="Iron 6, Pipe 2, Cable 2", buffer=200, power=12, time=6, inputs="Stone 2, Sand 2, Water 10", outputs="Concrete 4"),
    "Chemical Plant": dict(
        category=MACHINE, pt="Laboratório químico",
        pt_text="Faz plástico, explosivo e carbono com gases e restos.",
        en_text="Makes plastic, explosives and carbon from gases and remains.",
        cost="Steel 4, Glass 4, Pipe 6, EletronicParts 3", buffer=300, power=24, capacity=60,
        recipes=[(8, "Carbon 10, Hydrogen 20", "Plastic 2"), (8, "Sulfur 1, Coal 2", "Explosive 2"), (6, "Biomass 2", "Carbon 20, Water 5")]),
    "Circuit Factory": dict(
        category=MACHINE, pt="Fábrica de circuitos",
        pt_text="Um laser grava circuitos e fecha células de bateria.",
        en_text="A laser draws circuits and closes battery cells.",
        cost="Steel 6, Glass 3, Gold 2, EletronicParts 6", buffer=400, power=32,
        recipes=[(12, "EletronicParts 2, Plastic 1, Gold 1", "Circuit 1"), (10, "Copper 2, Sulfur 1, Plastic 1", "BatteryCell 1")]),
    "Ammo Factory": dict(
        category=MACHINE, pt="Fábrica de munição",
        pt_text="Enche cartuchos e foguetes. Ligue nas torres com tubos de item.",
        en_text="Fills cartridges and rockets. Connect it to the towers with item tubes.",
        cost="Steel 4, Iron 6, EletronicParts 3", buffer=250, power=16, capacity=100, explosion=3,
        recipes=[(5, "Iron 1, Explosive 1", "Ammo 20"), (6, "Copper 1, Coal 1", "Ammo 8"), (10, "Steel 1, Explosive 2", "Rocket 2")]),
    "Greenhouse": dict(
        category=MACHINE, pt="Estufa",
        pt_text="Planta com água e carbono: dá madeira e oxigênio, ou cultiva biomassa.",
        en_text="Plants with water and carbon: it gives wood and oxygen, or grows biomass.",
        cost="Glass 8, Wood 4, Pipe 2", buffer=200, power=10, capacity=60, health=70,
        recipes=[(12, "Water 10, Carbon 5", "Wood 2, Oxygen 5"), (15, "Water 15, Biomass 1", "Biomass 3")]),
    "Centrifuge": dict(
        category=MACHINE, pt="Centrífuga",
        pt_text="Gira o urânio bem rápido até virar combustível nuclear.",
        en_text="Turns uranium very fast until it becomes nuclear fuel.",
        cost="Steel 10, Circuit 3, Titanium 4", buffer=800, power=64, time=20, inputs="Uranium 2", outputs="NuclearFuel 1", health=180, explosion=2.5),
    "Crystal Press": dict(
        category=MACHINE, pt="Prensa de cristal",
        pt_text="Esmaga carbono até virar diamante, ou cresce cristais da nebulosa.",
        en_text="Crushes carbon into diamonds, or grows nebula crystals.",
        cost="Steel 12, Circuit 4, Titanium 6", buffer=1000, power=80, capacity=150, health=200,
        recipes=[(30, "Carbon 50", "Diamond 1"), (40, "Diamond 1, Glass 4", "NebulaCrystal 2")]),
    "Floodlight": dict(
        category=MACHINE, pt="Holofote",
        pt_text="Ilumina a base à noite. Gasta pouca energia.",
        en_text="Lights the base at night. It uses little energy.",
        cost="Iron 2, Glass 1, Cable 1", buffer=60, power=2, time=1, health=40, target=0, extra="lamp"),

    # Pipes
    "Wire": dict(old="Pipe/WirePipe", category=WIRE, pt="Cabo de energia",
                 pt_text="Leva energia dos geradores para as máquinas.",
                 en_text="Takes energy from the generators to the machines.", cost="Cable 1", health=20, target=0),
    "Gas Pipe": dict(old="Pipe/GasPipe", category=GAS, pt="Tubo de gás",
                     pt_text="Leva gases e água entre máquinas e tanques.",
                     en_text="Takes gases and water between machines and tanks.", cost="Pipe 1", health=30, target=0),
    "Item Tube": dict(category=TRANSPORT, pt="Tubo de itens",
                      pt_text="Leva materiais entre máquinas, depósitos, geradores e torres.",
                      en_text="Takes materials between machines, warehouses, generators and towers.", cost="Iron 1", health=30, target=0),

    # Storages
    "Warehouse": dict(category=STORAGE, pt="Depósito",
                      pt_text="Guarda até 500 de cada material e entrega pelos tubos de itens.",
                      en_text="Stores up to 500 of each material and gives them by the item tubes.",
                      cost="Iron 8, Wood 4", capacity=500, solids=1, health=200),
    "Battery": dict(category=STORAGE, pt="Bateria",
                    pt_text="Guarda a energia que sobra e entrega quando os geradores não dão conta.",
                    en_text="Stores the energy that is left and gives it when the generators aren't enough.",
                    cost="Iron 4, Copper 6, EletronicParts 4", buffer=4000, inputs="Energy 1", outputs="Energy 1", health=120, explosion=1.8),
    "Water Tank": dict(category=STORAGE, pt="Tanque de água", pt_text="Guarda até 1000 de água.", en_text="Stores up to 1000 of water.",
                       cost="Iron 6, Glass 2, Pipe 2", inputs="Water 1", capacity=1000, health=150),
    "Hydrogen Tank": dict(category=STORAGE, pt="Tanque de hidrogênio", pt_text="Guarda até 1000 de hidrogênio. Cuidado: explode.",
                          en_text="Stores up to 1000 of hydrogen. Careful: it explodes.",
                          cost="Iron 6, Copper 2, Pipe 2", inputs="Hydrogen 1", capacity=1000, health=120, explosion=4),
    "Oxygen Tank": dict(category=STORAGE, pt="Tanque de oxigênio", pt_text="Guarda até 1000 de oxigênio.", en_text="Stores up to 1000 of oxygen.",
                        cost="Iron 6, Copper 2, Pipe 2", inputs="Oxygen 1", capacity=1000, health=120, explosion=2),
    "Carbon Tank": dict(category=STORAGE, pt="Tanque de carbono", pt_text="Guarda até 1000 de carbono.", en_text="Stores up to 1000 of carbon.",
                        cost="Iron 6, Copper 2, Pipe 2", inputs="Carbon 1", capacity=1000, health=150),

    # Defenses
    "Gun Turret": dict(category=DEFENSE, pt="Torre metralhadora",
                       pt_text="Atira sozinha no inimigo mais perto. Precisa de munição e de pouca energia.",
                       en_text="Shoots the closest enemy by itself. It needs ammo and a little energy.",
                       cost="Iron 8, Copper 4, EletronicParts 3", buffer=100, power=1, inputs="Ammo 1", capacity=120, health=220,
                       extra="turret", turret=(BULLET, 9, 9, .16, (0, .16, .55))),
    "Laser Turret": dict(category=DEFENSE, pt="Torre laser",
                         pt_text="Queima de longe. Não usa munição, só bastante energia.",
                         en_text="Burns from far away. It uses no ammo, only a lot of energy.",
                         cost="Steel 8, Glass 4, Circuit 2, EletronicParts 4", buffer=400, power=20, health=200,
                         extra="turret", turret=(LASER, 12, 30, .8, (0, .19, .4))),
    "Tesla Coil": dict(category=DEFENSE, pt="Bobina de Tesla",
                       pt_text="O raio pula entre até 4 inimigos. Ótima contra grupos.",
                       en_text="The ray jumps between up to 4 enemies. Great against groups.",
                       cost="Copper 12, Steel 6, Circuit 2, BatteryCell 2", buffer=500, power=45, health=220,
                       extra="turret", turret=(ELECTRIC, 6.5, 38, 1.2, (0, 1.0, 0))),
    "Flame Turret": dict(category=DEFENSE, pt="Torre lança-chamas",
                         pt_text="Curto alcance, mas queima todos na frente. Usa hidrogênio.",
                         en_text="Short range, but it burns everything in front of it. Uses hydrogen.",
                         cost="Steel 6, Pipe 6, EletronicParts 3", buffer=100, power=1, inputs="Hydrogen 1", capacity=100, health=260, explosion=2,
                         extra="turret", turret=(FIRE, 4.5, 7, .15, (0, .15, .55))),
    "Rocket Turret": dict(category=DEFENSE, pt="Torre de foguetes",
                          pt_text="Foguetes de longo alcance, que explodem em área.",
                          en_text="Rockets with a long range, that explode in an area.",
                          cost="Titanium 6, Steel 8, Circuit 3", buffer=200, power=10, inputs="Rocket 1", capacity=20, health=240, explosion=2.5,
                          extra="turret", turret=(ROCKET, 15, 90, 2.5, (0, .35, .3))),
    "Repair Station": dict(category=DEFENSE, pt="Estação de reparo",
                           pt_text="Conserta as construções em volta e cura você, usando energia.",
                           en_text="Repairs the buildings around it and heals you, using energy.",
                           cost="Steel 4, Circuit 1, EletronicParts 4", buffer=300, power=15, health=150, extra="repair"),
    "Concrete Wall": dict(category=DEFENSE, pt="Muro de concreto", pt_text="Segura os inimigos enquanto as torres trabalham.",
                          en_text="Holds the enemies while the towers work.", cost="Concrete 2", health=500, target=0),
    "Steel Wall": dict(category=DEFENSE, pt="Muro de aço", pt_text="O muro mais forte.", en_text="The strongest wall.",
                       cost="Steel 3, Concrete 1", health=1400, target=0),
    "Land Mine": dict(category=DEFENSE, pt="Mina terrestre", pt_text="Explode quando um inimigo pisa. Só funciona uma vez.",
                      en_text="Explodes when an enemy steps on it. It only works once.", cost="Iron 1, Explosive 2", health=30, target=0, extra="mine"),

    # Food
    "Garden": dict(
        category=MACHINE, pt="Horta",
        pt_text="Planta verduras com água ou gelo, até no espaço. Com biomassa rende o dobro.",
        en_text="Grows vegetables with water or ice, even in space. Biomass doubles it.",
        cost="Iron 4, Pipe 2, Cable 2", buffer=150, power=6, capacity=40, health=80,
        recipes=[(60, "Ice 1", "Vegetable 2"), (60, "Water 10", "Vegetable 2"), (60, "Water 10, Biomass 1", "Vegetable 4")]),
    "Kitchen": dict(
        category=MACHINE, pt="Cozinha",
        pt_text="Faz sopa de verduras, ou ensopado com carne alienígena, que também cura.",
        en_text="Makes vegetable soup, or a stew with alien meat, that also heals.",
        cost="Iron 6, Copper 3, Cable 2", buffer=200, power=10, health=100,
        recipes=[(8, "Vegetable 3", "Soup 1"), (12, "AlienMeat 1, Vegetable 2", "Stew 1")]),
}
