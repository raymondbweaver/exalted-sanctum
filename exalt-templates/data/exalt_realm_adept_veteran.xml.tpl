<Objects>
  <!--@exalt Object id="Reef Seahorse" type="0xc0bc" from="adept" sha="20b34801" -->
  <!--@exalt Object id="Reef Turtle" type="0xc0bd" from="adept" sha="44f15f82" -->
  <!--@exalt Object id="Reef Octopus" type="0xc0be" from="adept" sha="a5e3f60d" -->
  <!--@exalt Object id="Reef Narwhal" type="0xc0bf" from="adept" sha="d1b41fde" -->
  <!--@exalt Object id="Reef Walrus" type="0xc0c0" from="adept" sha="74f10725" -->
  <!--@exalt Object id="Reef Leviathan" type="0x5580" from="adept" sha="c209fe0b" -->
  <!--@exalt Object id="Shipwreck Ghost" type="0xc2ed" from="adept" sha="63715fd7" -->
  <!--@exalt Object id="Shipwreck Pirate" type="0xc2ee" from="adept" sha="3abbf7c6" -->
  <!--@exalt Object id="Shipwreck Hag" type="0xc2ef" from="adept" sha="2e4de8b7" -->
  <!--@exalt Object id="Shipwreck Hag Whirlpool" type="0xc2f0" from="adept" sha="c6f3b20e" -->
  <!--@exalt Object id="Shipwreck Sailor" type="0xc2f1" from="adept" sha="b9b12d60" -->
  <!--@exalt Object id="Shipwreck Elemental" type="0xc2f2" from="adept" sha="763d58cf" -->
  <!--@exalt Object id="Shipwreck Haunted Chest" type="0xCCD0" from="adept" sha="c8d26add" -->
  <!--@exalt Object id="Dead Church Necromancer" type="0xc1db" from="adept" sha="687309e4" -->
  <!--@exalt Object id="Dead Church Skeleton" type="0xc107" from="adept" sha="f88b0e84" -->
  <!--@exalt Object id="Dead Church Vampire" type="0xc1dc" from="adept" sha="b44cefdb" -->
  <!--@exalt Object id="Dead Church Bat" type="0xc1dd" from="adept" sha="6c825b96" -->
  <!--@exalt Object id="Dead Church Cleric" type="0xc106" from="adept" sha="6876560e" -->
  <!--@exalt Object id="Dead Church Nun" type="0xc1de" from="adept" sha="ee865779" -->
  <!--@exalt Object id="Dead Church Revenant" type="0xc108" from="adept" sha="8ec17572" -->
  <Object type="0xc1df" id="City Jester">
      <DisplayId>Unsung Jester</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>16</Index>
      </AnimatedTexture>
      <HitSound>monster/cubes_hit</HitSound>
      <DeathSound>monster/cubes_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>1000</MaxHitPoints>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Defense>0</Defense>
      <Terrain>Abandoned</Terrain>
      <Group>Abandoned City Mobs</Group>
      <SpawnProb>1.0</SpawnProb>
      <Exp>200</Exp>
      <BXP>1000</BXP>
      <RealmScore biome="Abandoned">10</RealmScore>
      <Projectile id="1">
        <ObjectId>City Jester 1</ObjectId>
        <Speed>35</Speed>
        <Damage>50</Damage>
        <LifetimeMS>1300</LifetimeMS>
        <Size>150</Size>
      </Projectile>
      <Projectile id="2">
        <ObjectId>City Jester 2</ObjectId>
        <Speed>80</Speed>
        <Damage>70</Damage>
        <LifetimeMS>1500</LifetimeMS>
        <Size>130</Size>
        <ConditionEffect duration="1.8">Unstable</ConditionEffect>
      </Projectile>
      <KillStat stat="Abandoned City" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
      <Labels>ENEMY,MINION,ABANDONED,GOD,MINION_MID,ADEPT</Labels>
    </Object>
  <Object type="0xc1e1" id="City Gladiator">
      <DisplayId>Nameless Gladiator</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>17</Index>
      </AnimatedTexture>
      <HitSound>monster/cubes_hit</HitSound>
      <DeathSound>monster/cubes_death</DeathSound>
      <Size>80</Size>
      <MaxHitPoints>1700</MaxHitPoints>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Defense>10</Defense>
      <Terrain>Abandoned</Terrain>
      <Group>Abandoned City Mobs</Group>
      <SpawnProb>1.0</SpawnProb>
      <Exp>200</Exp>
      <BXP>1000</BXP>
      <RealmScore biome="Abandoned">10</RealmScore>
      <Projectile id="0">
        <ObjectId>City Gladiator 1</ObjectId>
        <Damage>120</Damage>
        <Speed>80</Speed>
        <LifetimeMS>800</LifetimeMS>
        <Size>140</Size>
        <ConditionEffect duration="3">Dazed</ConditionEffect>
      </Projectile>
      <Projectile id="1">
        <ObjectId>City Gladiator 2</ObjectId>
        <Damage>60</Damage>
        <Speed>50</Speed>
        <LifetimeMS>1100</LifetimeMS>
        <Size>120</Size>
        <ConditionEffect duration="3">Exposed</ConditionEffect>
      </Projectile>
      <KillStat stat="Abandoned City" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
      <Labels>ENEMY,MINION,ABANDONED,GOD,MINION_MID,ADEPT</Labels>
    </Object>
  <Object type="0xc1e2" id="City Satyr">
      <DisplayId>Vagabond Satyr</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>18</Index>
      </AnimatedTexture>
      <HitSound>monster/cubes_hit</HitSound>
      <DeathSound>monster/cubes_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>1700</MaxHitPoints>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Defense>0</Defense>
      <Terrain>Abandoned</Terrain>
      <Group>Abandoned City Mobs</Group>
      <SpawnProb>1.0</SpawnProb>
      <Exp>200</Exp>
      <BXP>1000</BXP>
      <RealmScore biome="Abandoned">10</RealmScore>
      <Projectile id="0">
        <ObjectId>City Satyr 1</ObjectId>
        <Speed>80</Speed>
        <Damage>77</Damage>
        <LifetimeMS>600</LifetimeMS>
        <Size>110</Size>
        <ConditionEffect duration="3">Bleeding</ConditionEffect>
      </Projectile>
      <KillStat stat="Abandoned City" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
      <Labels>ENEMY,MINION,ABANDONED,GOD,MINION_MID,ADEPT</Labels>
    </Object>
  <!--@exalt Object id="City Medusa" type="0x5581" from="adept" sha="b8d65e8a" -->
  <!--@exalt Object id="City Beholder" type="0x5582" from="adept" sha="f6e78c2b" -->
  <!--@exalt Object id="City Flying Brain" type="0x5583" from="adept" sha="1e336194" -->
  <!--@exalt Object id="City Slime God" type="0x5584" from="adept" sha="595aac7d" -->
  <!--@exalt Object id="City Ent God" type="0x5585" from="adept" sha="363023a0" -->
  <!--@exalt Object id="City Djinn" type="0x5587" from="adept" sha="9514214c" -->
  <!--@exalt Object id="City Rock Bot" type="0x9BA" from="adept" sha="182d91ec" -->
  <!--@exalt Object id="City Paper Bot" type="0x9BB" from="adept" sha="871d1991" -->
  <!--@exalt Object id="City Steel Bot" type="0x9BC" from="adept" sha="13bf2218" -->
  <!--@exalt Object id="Hell White Demon" type="0x5588" from="adept" sha="04f9314c" -->
  <!--@exalt Object id="Hell Skeleton" type="0xc2e8" from="adept" sha="ff51a966" -->
  <!--@exalt Object id="Hell Ghost" type="0xc2e9" from="adept" sha="d4baec4c" -->
  <!--@exalt Object id="Hell Dog 1" type="0xc2ea" from="adept" sha="014144cd" -->
  <!--@exalt Object id="Hell Dog 2" type="0xc2eb" from="adept" sha="ad3ffeca" -->
  <!--@exalt Object id="Hell Dragon" type="0xc2ec" from="adept" sha="ab4b76e2" -->
  <!--@exalt Object id="Hell Dog 3" type="0xc3d2" from="adept" sha="6eb9e9fd" -->
  <!--@exalt Object id="Hell Skull" type="0xc3d3" from="adept" sha="7a188e2b" -->
  <!--@exalt Object id="Sprite Forest God" type="0x4544" from="adept" sha="1ebddf6b" -->
  <!--@exalt Object id="Sprite Forest Child" type="0x4545" from="adept" sha="63085096" -->
  <!--@exalt Object id="Sprite Forest Fire God" type="0x4546" from="adept" sha="f2c87418" -->
  <!--@exalt Object id="Sprite Forest Poison God" type="0x4547" from="adept" sha="9d97be10" -->
  <!--@exalt Object id="Sprite Forest Electric God" type="0x4548" from="adept" sha="6fe9b582" -->
  <!--@exalt Object id="Sprite Forest Dark God" type="0x4549" from="adept" sha="e3f6f048" -->
  <!--@exalt Object id="Sprite Forest Nature God" type="0x454a" from="adept" sha="c776a137" -->
  <!--@exalt Object id="Sprite Forest Dog" type="0xc32f" from="adept" sha="8762f7c4" -->
  <!--@exalt Object id="Hallows Banshee" type="0x45ea" from="adept" sha="213aa4cf" -->
  <!--@exalt Object id="Hallows Wraith" type="0x45eb" from="adept" sha="f5e61c11" -->
  <!--@exalt Object id="Hallows Skeleton" type="0x45ec" from="adept" sha="335be8ab" -->
  <!--@exalt Object id="Hallows Werewolf" type="0x45ed" from="adept" sha="c6bfafc0" -->
  <!--@exalt Object id="Hallows Beholder" type="0x45ee" from="adept" sha="751b78ac" -->
  <!--@exalt Object id="Hallows Brute" type="0x45ef" from="adept" sha="ce8861f9" -->
  <!--@exalt Object id="Hallows Horseman" type="0x55C3" from="adept" sha="08b8c8f4" -->
  <!--@exalt Object id="Hallows Ghost God" type="0x5586" from="adept" sha="d2b9a424" -->
  <!--@exalt Object id="Deep Sea Squid" type="0x7230" from="veteran" sha="990af88e" -->
  <!--@exalt Object id="Deep Sea Hydra" type="0x7231" from="veteran" sha="c9dc766b" -->
  <!--@exalt Object id="Deep Sea Siren" type="0x7232" from="veteran" sha="0dfa315e" -->
  <!--@exalt Object id="Deep Sea Kraken" type="0x7225" from="veteran" sha="99300e9b" -->
  <!--@exalt Object id="Deep Sea Jellyfish" type="0x7219" from="veteran" sha="29641f7a" -->
  <!--@exalt Object id="Deep Sea Submarine" type="0x7b15" from="veteran" sha="8b873425" -->
  <!--@exalt Object id="New Corsair Crab" type="0x55C4" from="veteran" sha="1d08246b" -->
  <!--@exalt Object id="Carboniferous Mantis" type="0x265C" from="veteran" sha="c0a7551c" -->
  <!--@exalt Object id="Carboniferous Dinosaur" type="0x265B" from="veteran" sha="29e1a653" -->
  <!--@exalt Object id="Carboniferous Flytrap" type="0x79be" from="veteran" sha="dfb085a7" -->
  <!--@exalt Object id="Carboniferous Flytrap Minion" type="0x02FC" from="veteran" sha="5c91970d" -->
  <!--@exalt Object id="Carboniferous Spider" type="0x776d" from="veteran" sha="1a016f04" -->
  <!--@exalt Object id="Carboniferous Spider Minion" type="0x776e" from="veteran" sha="f53d2d00" -->
  <!--@exalt Object id="Carboniferous Bush Monster" type="0x776f" from="veteran" sha="ed7bfb68" -->
  <!--@exalt Object id="Carboniferous Dragonfly" type="0x397a" from="veteran" sha="b6d9b656" -->
  <!--@exalt Object id="New Sting Spider" type="0x55C5" from="veteran" sha="6122b8d8" -->
  <!--@exalt Object id="Sanguine Thorn" type="0x265D" from="veteran" sha="b5a9fbe8" -->
  <!--@exalt Object id="Sanguine Thorn Emitter" type="0x265E" from="veteran" sha="f3435150" -->
  <!--@exalt Object id="Sanguine Thorn Target" type="0x265F" from="veteran" sha="ab37b46f" -->
  <!--@exalt Object id="Sanguine Thorn Spawner" type="0x2660" from="veteran" sha="1ace48fa" -->
  <!--@exalt Object id="Sanguine Ooze" type="0x7b90" from="veteran" sha="924c59ac" -->
  <!--@exalt Object id="Sanguine Ooze Puddle" type="0x02FF" from="veteran" sha="da040ad3" -->
  <!--@exalt Object id="Sanguine Hound" type="0x7b91" from="veteran" sha="27278516" -->
  <!--@exalt Object id="Sanguine Treant" type="0x7b92" from="veteran" sha="04dbe6e3" -->
  <!--@exalt Object id="Sanguine Archer" type="0x7b93" from="veteran" sha="a6037a85" -->
  <!--@exalt Object id="Sanguine Harpy" type="0x7b94" from="veteran" sha="7c7256a0" -->
  <!--@exalt Object id="Sanguine Ghoul" type="0x7b95" from="veteran" sha="3c3c0c15" -->
  <!--@exalt Object id="Floral Sunflower" type="0x2664" from="veteran" sha="33d421de" -->
  <!--@exalt Object id="Floral Dragon" type="0x2662" from="veteran" sha="537cc2d3" -->
  <!--@exalt Object id="Floral Tiger" type="0x2663" from="veteran" sha="d8e4ca1a" -->
  <!--@exalt Object id="Floral Rhino" type="0x2666" from="veteran" sha="ea1756b2" -->
  <!--@exalt Object id="Floral Hand" type="0x2661" from="veteran" sha="dc4a9602" -->
  <!--@exalt Object id="Floral Rafflesia" type="0x7312" from="veteran" sha="31b7a2a1" -->
  <!--@exalt Object id="Floral Lily" type="0x7313" from="veteran" sha="d0c16a09" -->
  <!--@exalt Object id="New Great Owl" type="0x55C6" from="veteran" sha="f84851fb" -->
  <Object type="0x7b14" id="Tundra Yeti">
      <DisplayId>Snow Yeti</DisplayId>
      <Group>Gods</Group>
      <Enemy />
      <RealmScore biome="RunicTundra">15</RealmScore>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>15</Index>
      </AnimatedTexture>
      <HitSound>monster/ogres_hit</HitSound>
      <DeathSound>monster/ogres_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>3000</MaxHitPoints>
      <Exp>500</Exp>
      <BXP>2500</BXP>
      <Defense>18</Defense>
      <Terrain>RunicTundra</Terrain>
      <SpawnProb>0.8</SpawnProb>
      <God />
      <Projectile id="0">
        <ObjectId>Tundra Yeti 1</ObjectId>
        <Speed>60</Speed>
        <Damage>110</Damage>
        <Size>100</Size>
        <LifetimeMS>2500</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <KillStat stat="BeastKills" />
      <KillStat stat="GodKills" />
      <Labels>ENEMY,MINION,RUNICTUNDRA,GOD,MINION_HIGH,VETERAN</Labels>
      <KillStat stat="Runic Tundra" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="Tundra Giant" type="0x7302" from="veteran" sha="11e7d8b6" -->
  <Object type="0x7303" id="Tundra Dragon">
      <DisplayId>Frost Dragon</DisplayId>
      <Group>Gods</Group>
      <Enemy />
      <RealmScore biome="RunicTundra">15</RealmScore>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>11</Index>
      </AnimatedTexture>
      <HitSound>monster/dragons_hit</HitSound>
      <DeathSound>monster/dragons_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>3000</MaxHitPoints>
      <Exp>500</Exp>
      <BXP>2500</BXP>
      <Defense>40</Defense>
      <Terrain>RunicTundra</Terrain>
      <SpawnProb>0.85</SpawnProb>
      <God />
      <Projectile id="0">
        <ObjectId>Tundra Dragon 1</ObjectId>
        <Speed>60</Speed>
        <Damage>125</Damage>
        <Size>110</Size>
        <LifetimeMS>2500</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Tundra Dragon 2</ObjectId>
        <Speed>80</Speed>
        <Damage>125</Damage>
        <Size>110</Size>
        <LifetimeMS>1875</LifetimeMS>
      </Projectile>
      <KillStat stat="BeastKills" />
      <KillStat stat="GodKills" />
      <Labels>ENEMY,MINION,RUNICTUNDRA,GOD,MINION_HIGH,VETERAN</Labels>
      <KillStat stat="Runic Tundra" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x2668" id="Tundra Troll">
      <DisplayId>Snow Troll</DisplayId>
      <Group>Gods</Group>
      <Enemy />
      <RealmScore biome="RunicTundra">15</RealmScore>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>12</Index>
      </AnimatedTexture>
      <HitSound>monster/cyclops_hit</HitSound>
      <DeathSound>monster/cyclops_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>2000</MaxHitPoints>
      <Exp>500</Exp>
      <BXP>2500</BXP>
      <Defense>35</Defense>
      <Terrain>RunicTundra</Terrain>
      <SpawnProb>0.8</SpawnProb>
      <God />
      <Projectile id="0">
        <ObjectId>Tundra Troll 1</ObjectId>
        <Speed>65</Speed>
        <Damage>120</Damage>
        <Size>110</Size>
        <LifetimeMS>2150</LifetimeMS>
        <TurnRate>75</TurnRate>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Tundra Troll 2</ObjectId>
        <Speed>75</Speed>
        <Damage>110</Damage>
        <Size>100</Size>
        <LifetimeMS>2000</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <KillStat stat="BeastKills" />
      <KillStat stat="GodKills" />
      <Labels>ENEMY,MINION,RUNICTUNDRA,GOD,MINION_HIGH,VETERAN</Labels>
      <KillStat stat="Runic Tundra" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x2667" id="Tundra Golem">
      <DisplayId>Runic Golem</DisplayId>
      <Group>Gods</Group>
      <Enemy />
      <RealmScore biome="RunicTundra">15</RealmScore>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>13</Index>
      </AnimatedTexture>
      <HitSound>monster/golems_hit</HitSound>
      <DeathSound>monster/golems_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>5000</MaxHitPoints>
      <Exp>500</Exp>
      <BXP>2500</BXP>
      <Defense>15</Defense>
      <Terrain>RunicTundra</Terrain>
      <SpawnProb>0.5</SpawnProb>
      <God />
      <Projectile id="0">
        <ObjectId>Tundra Golem 1</ObjectId>
        <Speed>70</Speed>
        <Damage>75</Damage>
        <Size>110</Size>
        <LifetimeMS>2300</LifetimeMS>
        <ProtectFromSink />
        <ArmorPiercing />
        <MultiHit />
      </Projectile>
      <KillStat stat="BeastKills" />
      <KillStat stat="GodKills" />
      <Labels>ENEMY,MINION,RUNICTUNDRA,GOD,MINION_HIGH,VETERAN</Labels>
      <KillStat stat="Runic Tundra" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x2665" id="Tundra Wolf">
      <DisplayId>Snow Wolf</DisplayId>
      <Group>Gods</Group>
      <Enemy />
      <RealmScore biome="RunicTundra">15</RealmScore>
      <ArcaneStyle id="Yokai">High Violet Inferno Flipbook Style</ArcaneStyle>
      <Class>Character</Class>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>14</Index>
      </AnimatedTexture>
      <HitSound>monster/abyss_brutes_hit</HitSound>
      <DeathSound>monster/abyss_brutes_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>2000</MaxHitPoints>
      <Exp>500</Exp>
      <BXP>2500</BXP>
      <Defense>15</Defense>
      <Terrain>RunicTundra</Terrain>
      <SpawnProb>0.6</SpawnProb>
      <God />
      <Projectile id="0">
        <ObjectId>Tundra Wolf 2</ObjectId>
        <Speed>0</Speed>
        <Damage>120</Damage>
        <Size>110</Size>
        <LifetimeMS>2000</LifetimeMS>
        <MultiHit />
        <ConditionEffect duration="3.0">Slowed</ConditionEffect>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Tundra Wolf 1</ObjectId>
        <Speed>80</Speed>
        <Damage>75</Damage>
        <Size>110</Size>
        <LifetimeMS>1875</LifetimeMS>
        <ArmorPiercing />
      </Projectile>
      <KillStat stat="BeastKills" />
      <KillStat stat="GodKills" />
      <Labels>ENEMY,MINION,RUNICTUNDRA,GOD,MINION_HIGH,VETERAN</Labels>
      <KillStat stat="Runic Tundra" />
      <Presentation>
        <Style id="SetYokai">
          <StyleStep id="Yokai">SetArcaneStyle</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="Tundra Archer" type="0x7373" from="veteran" sha="fe63dd7d" -->
  <!--@exalt Object id="Tundra Knight" type="0x7375" from="veteran" sha="c1047982" -->
  <!--@exalt Object id="Tundra Wizard" type="0x7399" from="veteran" sha="9a719c39" -->
  <!--@exalt Object id="White Demon Spiral" type="0xc00d" from="projectiles" sha="b6174da7" -->
  <!--@exalt Object id="Sprite God Bolt" type="0xc00e" from="projectiles" sha="e50587a9" -->
  <!--@exalt Object id="Sprite God Boomerang" type="0xc00f" from="projectiles" sha="7092aea4" -->
  <!--@exalt Object id="Djinn Orb" type="0xc010" from="projectiles" sha="ad0981a3" -->
  <!--@exalt Object id="Flying Brain Cortex" type="0xc013" from="projectiles" sha="c8c1544e" -->
  <!--@exalt Object id="Ghost God Spike" type="0xc015" from="projectiles" sha="2021db9a" -->
  <!--@exalt Object id="Headless Horseman Pumpkin" type="0xc016" from="projectiles" sha="aeb854dc" -->
  <!--@exalt Object id="Headless Horseman Blast" type="0xc017" from="projectiles" sha="6be409db" -->
  <!--@exalt Object id="Headless Horseman Shockwave" type="0xc018" from="projectiles" sha="6b01a03a" -->
  <!--@exalt Object id="Construct Steel Blast" type="0xc01a" from="projectiles" sha="495c4464" -->
  <!--@exalt Object id="Construct Wood Bolt" type="0xc01b" from="projectiles" sha="4647e34e" -->
  <!--@exalt Object id="Construct Rock Ball" type="0xc01c" from="projectiles" sha="2a5cb519" -->
  <!--@exalt Object id="Sting Spider Bite" type="0xc022" from="projectiles" sha="d1b1227f" -->
  <!--@exalt Object id="Sting Spider Tail" type="0xc023" from="projectiles" sha="08fadd64" -->
  <!--@exalt Object id="Sharp Pink Star" type="0xc026" from="projectiles" sha="5817771c" -->
  <!--@exalt Object id="Corsair Crab Orb" type="0xb5e9" from="projectiles" sha="2f6c96f7" -->
  <!--@exalt Object id="Corsair Crab Wave" type="0xb5ea" from="projectiles" sha="e7f5fc61" -->
  <!--@exalt Object id="Reef Seahorse 1" type="0x53fc" from="projectiles" sha="8c09cfb4" -->
  <!--@exalt Object id="Reef Seahorse 2" type="0x53fd" from="projectiles" sha="3820a0dc" -->
  <!--@exalt Object id="Reef Turtle 1" type="0x53fe" from="projectiles" sha="4be985b2" -->
  <!--@exalt Object id="Reef Octopus 1" type="0x53ff" from="projectiles" sha="9f7f4c61" -->
  <!--@exalt Object id="Reef Narwhal 1" type="0x5402" from="projectiles" sha="d72771bc" -->
  <!--@exalt Object id="Reef Walrus 1" type="0x5405" from="projectiles" sha="21c15e0f" -->
  <!--@exalt Object id="Reef Leviathan 1" type="0x5406" from="projectiles" sha="c2871500" -->
  <!--@exalt Object id="Reef Leviathan 2" type="0x5407" from="projectiles" sha="81983865" -->
  <!--@exalt Object id="Shipwreck Ghost 1" type="0x5408" from="projectiles" sha="7bbad1f7" -->
  <!--@exalt Object id="Shipwreck Pirate 1" type="0x5409" from="projectiles" sha="f8ed6bde" -->
  <!--@exalt Object id="Shipwreck Hag 1" type="0x540a" from="projectiles" sha="118c518a" -->
  <!--@exalt Object id="Shipwreck Hag 2" type="0x540b" from="projectiles" sha="44845284" -->
  <!--@exalt Object id="Shipwreck Hag Whirlpool 1" type="0x540c" from="projectiles" sha="916419a2" -->
  <!--@exalt Object id="Shipwreck Sailor 1" type="0x540d" from="projectiles" sha="94289deb" -->
  <!--@exalt Object id="Shipwreck Elemental 1" type="0x540e" from="projectiles" sha="2e0c325e" -->
  <!--@exalt Object id="Shipwreck Elemental 2" type="0x540f" from="projectiles" sha="76a4d437" -->
  <!--@exalt Object id="Shipwreck Haunted Chest 1" type="0x5410" from="projectiles" sha="5c3ce142" -->
  <!--@exalt Object id="Dead Church Necromancer 1" type="0x5411" from="projectiles" sha="c15868bc" -->
  <!--@exalt Object id="Dead Church Necromancer 3" type="0x5413" from="projectiles" sha="8fadc2b7" -->
  <!--@exalt Object id="Dead Church Necromancer 4" type="0x5414" from="projectiles" sha="3ac721fd" -->
  <!--@exalt Object id="Dead Church Skeleton 1" type="0x5415" from="projectiles" sha="6a3e452b" -->
  <!--@exalt Object id="Dead Church Vampire 1" type="0x5416" from="projectiles" sha="bd040ce8" -->
  <!--@exalt Object id="Dead Church Bat 1" type="0x5417" from="projectiles" sha="fc8dca2c" -->
  <!--@exalt Object id="Dead Church Cleric 1" type="0x5418" from="projectiles" sha="f8578126" -->
  <!--@exalt Object id="Dead Church Nun 1" type="0x5419" from="projectiles" sha="bfd23d1d" -->
  <!--@exalt Object id="Dead Church Nun 2" type="0x541a" from="projectiles" sha="9a0d95d1" -->
  <!--@exalt Object id="Dead Church Revenant 1" type="0x541b" from="projectiles" sha="67ab745e" -->
  <!--@exalt Object id="Dead Church Revenant 2" type="0x541c" from="projectiles" sha="5c978b9d" -->
  <!--@exalt Object id="City Jester 1" type="0x541d" from="projectiles" sha="126700bb" -->
  <!--@exalt Object id="City Jester 2" type="0x541e" from="projectiles" sha="e89df5fb" -->
  <!--@exalt Object id="City Gladiator 1" type="0x541f" from="projectiles" sha="057ee7ee" -->
  <!--@exalt Object id="City Gladiator 2" type="0x5420" from="projectiles" sha="63531e09" -->
  <!--@exalt Object id="City Satyr 1" type="0x5421" from="projectiles" sha="13341b7c" -->
  <!--@exalt Object id="City Medusa 1" type="0x5422" from="projectiles" sha="3ded4fea" -->
  <!--@exalt Object id="City Beholder 1" type="0x5423" from="projectiles" sha="9f5bdb45" -->
  <!--@exalt Object id="City Slime God 1" type="0x5424" from="projectiles" sha="a73da7df" -->
  <!--@exalt Object id="City Slime God 2" type="0x5425" from="projectiles" sha="32230a73" -->
  <!--@exalt Object id="City Ent God 1" type="0x5427" from="projectiles" sha="21f69584" -->
  <!--@exalt Object id="Hell Skeleton 1" type="0x5429" from="projectiles" sha="b9b717a5" -->
  <!--@exalt Object id="Hell Ghost 1" type="0x542a" from="projectiles" sha="dd87d63b" -->
  <!--@exalt Object id="Hell Dog 1 1" type="0x542b" from="projectiles" sha="ecc4782e" -->
  <!--@exalt Object id="Hell Dog 2 1" type="0x542c" from="projectiles" sha="48409ff2" -->
  <!--@exalt Object id="Hell Dragon 1" type="0x542d" from="projectiles" sha="4c31b19e" -->
  <!--@exalt Object id="Hell Dog 3 1" type="0x542e" from="projectiles" sha="4b8f08ce" -->
  <!--@exalt Object id="Hell Skull 1" type="0x542f" from="projectiles" sha="e842f2ac" -->
  <!--@exalt Object id="Hell Skull 2" type="0x5430" from="projectiles" sha="27cc97e9" -->
  <!--@exalt Object id="Sprite Forest Fire God 1" type="0x5431" from="projectiles" sha="c52609a9" -->
  <!--@exalt Object id="Sprite Forest Fire God 2" type="0x5432" from="projectiles" sha="ebd5260f" -->
  <!--@exalt Object id="Sprite Forest Poison God 1" type="0x5433" from="projectiles" sha="7ad11922" -->
  <!--@exalt Object id="Sprite Forest Poison God 2" type="0x5434" from="projectiles" sha="8769ff13" -->
  <!--@exalt Object id="Sprite Forest Electric God 1" type="0x5435" from="projectiles" sha="36cf6b0e" -->
  <!--@exalt Object id="Sprite Forest Electric God 2" type="0x5436" from="projectiles" sha="4d2e59e3" -->
  <!--@exalt Object id="Sprite Forest Dark God 1" type="0x5437" from="projectiles" sha="33ecfa6e" -->
  <!--@exalt Object id="Sprite Forest Dark God 2" type="0x5438" from="projectiles" sha="0c89271a" -->
  <!--@exalt Object id="Sprite Forest Nature God 1" type="0x5439" from="projectiles" sha="317b002a" -->
  <!--@exalt Object id="Sprite Forest Nature God 2" type="0x543a" from="projectiles" sha="174ece89" -->
  <!--@exalt Object id="Sprite Forest Dog 1" type="0x543b" from="projectiles" sha="33b48b8e" -->
  <!--@exalt Object id="Hallows Banshee 1" type="0x543c" from="projectiles" sha="eb0b122b" -->
  <!--@exalt Object id="Hallows Banshee 2" type="0x543d" from="projectiles" sha="f76b8c69" -->
  <!--@exalt Object id="Hallows Wraith 1" type="0x543e" from="projectiles" sha="88f7477c" -->
  <!--@exalt Object id="Hallows Wraith 2" type="0x543f" from="projectiles" sha="ea6e37f8" -->
  <!--@exalt Object id="Hallows Skeleton 1" type="0x5440" from="projectiles" sha="827041e1" -->
  <!--@exalt Object id="Hallows Werewolf 1" type="0x5441" from="projectiles" sha="8c64bf0e" -->
  <!--@exalt Object id="Hallows Werewolf 2" type="0x5442" from="projectiles" sha="775ec772" -->
  <!--@exalt Object id="Hallows Beholder 1" type="0x5443" from="projectiles" sha="5b2f5ce0" -->
  <!--@exalt Object id="Hallows Beholder 2" type="0x5444" from="projectiles" sha="bcfd1fe9" -->
  <!--@exalt Object id="Hallows Brute 1" type="0x5445" from="projectiles" sha="a1b2887f" -->
  <!--@exalt Object id="Hallows Brute 2" type="0x5446" from="projectiles" sha="38a97331" -->
  <!--@exalt Object id="Deep Sea Squid 1" type="0x5447" from="projectiles" sha="0616d13b" -->
  <!--@exalt Object id="Deep Sea Squid 2" type="0x5448" from="projectiles" sha="f0617660" -->
  <!--@exalt Object id="Deep Sea Hydra 1" type="0x5449" from="projectiles" sha="c798fec1" -->
  <!--@exalt Object id="Deep Sea Hydra 2" type="0x544a" from="projectiles" sha="2f754dac" -->
  <!--@exalt Object id="Deep Sea Siren 1" type="0x544b" from="projectiles" sha="f65644bc" -->
  <!--@exalt Object id="Deep Sea Siren 2" type="0x544c" from="projectiles" sha="039d276c" -->
  <!--@exalt Object id="Deep Sea Kraken 1" type="0x544d" from="projectiles" sha="a90e0b7a" -->
  <!--@exalt Object id="Deep Sea Kraken 2" type="0x544e" from="projectiles" sha="b5ca861e" -->
  <!--@exalt Object id="Deep Sea Jellyfish 1" type="0x544f" from="projectiles" sha="3c819de0" -->
  <!--@exalt Object id="Deep Sea Jellyfish 2" type="0x5450" from="projectiles" sha="b07c6f72" -->
  <!--@exalt Object id="Deep Sea Submarine 1" type="0x5451" from="projectiles" sha="1ba4c389" -->
  <!--@exalt Object id="Deep Sea Submarine 2" type="0x5452" from="projectiles" sha="19952fc7" -->
  <!--@exalt Object id="Carboniferous Mantis 1" type="0x5453" from="projectiles" sha="b794ee47" -->
  <!--@exalt Object id="Carboniferous Mantis 2" type="0x5454" from="projectiles" sha="01d96ef3" -->
  <!--@exalt Object id="Carboniferous Dinosaur 1" type="0x5455" from="projectiles" sha="0d89e5cb" -->
  <!--@exalt Object id="Carboniferous Flytrap 1" type="0x5456" from="projectiles" sha="67c8b11f" -->
  <!--@exalt Object id="Carboniferous Spider 1" type="0x5457" from="projectiles" sha="8a536810" -->
  <!--@exalt Object id="Carboniferous Spider 2" type="0x5458" from="projectiles" sha="5681b8af" -->
  <!--@exalt Object id="Carboniferous Bush Monster 1" type="0x5459" from="projectiles" sha="47744055" -->
  <!--@exalt Object id="Carboniferous Dragonfly 1" type="0x545c" from="projectiles" sha="5db36e59" -->
  <!--@exalt Object id="Carboniferous Dragonfly 2" type="0x545d" from="projectiles" sha="40da7d75" -->
  <!--@exalt Object id="Sanguine Thorn 1" type="0x545e" from="projectiles" sha="9b9f7802" -->
  <!--@exalt Object id="Sanguine Ooze 1" type="0x545f" from="projectiles" sha="d862f893" -->
  <!--@exalt Object id="Sanguine Hound 1" type="0x5460" from="projectiles" sha="c6832c3c" -->
  <!--@exalt Object id="Sanguine Hound 2" type="0x5461" from="projectiles" sha="55423978" -->
  <!--@exalt Object id="Sanguine Treant 1" type="0x5462" from="projectiles" sha="3f164a32" -->
  <!--@exalt Object id="Sanguine Treant 2" type="0x5463" from="projectiles" sha="325c4090" -->
  <!--@exalt Object id="Sanguine Treant 3" type="0x5464" from="projectiles" sha="4f7ba118" -->
  <!--@exalt Object id="Sanguine Archer 1" type="0x5465" from="projectiles" sha="0639ecdf" -->
  <!--@exalt Object id="Sanguine Archer 2" type="0x5466" from="projectiles" sha="b08639d2" -->
  <!--@exalt Object id="Sanguine Harpy 1" type="0x5467" from="projectiles" sha="63b15988" -->
  <!--@exalt Object id="Sanguine Harpy 2" type="0x5468" from="projectiles" sha="de3abb32" -->
  <!--@exalt Object id="Sanguine Ghoul 1" type="0x5469" from="projectiles" sha="024c8f50" -->
  <!--@exalt Object id="Floral Sunflower 1" type="0x546a" from="projectiles" sha="b81762a1" -->
  <!--@exalt Object id="Floral Sunflower 2" type="0x546b" from="projectiles" sha="0507fd47" -->
  <!--@exalt Object id="Floral Dragon 1" type="0x546c" from="projectiles" sha="a50d44a3" -->
  <!--@exalt Object id="Floral Tiger 1" type="0x546d" from="projectiles" sha="7dec62b2" -->
  <!--@exalt Object id="Floral Rhino 1" type="0x546e" from="projectiles" sha="9b0c9fef" -->
  <!--@exalt Object id="Floral Hand 1" type="0x546f" from="projectiles" sha="0e807c3a" -->
  <!--@exalt Object id="Floral Rafflesia 1" type="0x5470" from="projectiles" sha="a8a16379" -->
  <!--@exalt Object id="Floral Lily 1" type="0x5471" from="projectiles" sha="111bcc16" -->
  <!--@exalt Object id="New Great Owl 1" type="0x5472" from="projectiles" sha="098688fa" -->
  <!--@exalt Object id="New Great Owl 2" type="0x5473" from="projectiles" sha="5aada156" -->
  <!--@exalt Object id="Tundra Yeti 1" type="0x5474" from="projectiles" sha="3bc7607e" -->
  <!--@exalt Object id="Tundra Giant 1" type="0x5475" from="projectiles" sha="5cae7d3d" -->
  <!--@exalt Object id="Tundra Giant 2" type="0x5476" from="projectiles" sha="386070bc" -->
  <!--@exalt Object id="Tundra Giant 3" type="0x5477" from="projectiles" sha="c1cebfe7" -->
  <!--@exalt Object id="Tundra Dragon 1" type="0x547b" from="projectiles" sha="a3161880" -->
  <!--@exalt Object id="Tundra Dragon 2" type="0x547c" from="projectiles" sha="c569302a" -->
  <!--@exalt Object id="Tundra Troll 1" type="0x547d" from="projectiles" sha="5b5b0b75" -->
  <!--@exalt Object id="Tundra Troll 2" type="0x547e" from="projectiles" sha="46b42b72" -->
  <!--@exalt Object id="Tundra Golem 1" type="0x547f" from="projectiles" sha="731beecd" -->
  <!--@exalt Object id="Tundra Wolf 1" type="0x5483" from="projectiles" sha="96ab2216" -->
  <!--@exalt Object id="Tundra Wolf 2" type="0x5484" from="projectiles" sha="79450d38" -->
  <!--@exalt Object id="Tundra Archer 1" type="0x5485" from="projectiles" sha="c89a9976" -->
  <!--@exalt Object id="Tundra Knight 1" type="0x5486" from="projectiles" sha="4ddf9340" -->
  <!--@exalt Object id="Tundra Wizard 1" type="0x5487" from="projectiles" sha="4d13a569" -->
  <!--@exalt Object id="Centipede Bullet Red" type="0x6360" from="wetlandsObjects" sha="a1657c01" -->
</Objects>
<!-- Last modified by raymond at 7:11 PM EST December 10th, 2026 -->
