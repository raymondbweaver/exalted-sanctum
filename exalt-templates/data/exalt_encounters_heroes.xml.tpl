<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <!--@exalt Object id="Slumbering Dragon" type="0x8726" from="heroes" sha="83a4b5ca" -->
  <!--@exalt Object id="Dragon's Treasure" type="0x8727" from="heroes" sha="db9b1496" -->
  <!--@exalt Object id="Dragon's Treasure Static" type="0xc7ad" from="heroes" sha="3bac5b0d" -->
  <!--@exalt Object id="False Sword in Stone Rocks" type="0x266F" from="heroes" sha="774cc3e7" -->
  <!--@exalt Object id="False Sword in the Stone Spawner" type="0x5624" from="heroes" sha="93ed266c" -->
  <!--@exalt Object id="False Sword in the Stone" type="0x86f9" from="heroes" sha="497d575e" -->
  <!--@exalt Object id="False Sword in the Stone Telegraph" type="0x86db" from="heroes" sha="42bdc7a5" -->
  <!--@exalt Object id="Insurgent Rebel Outpost Spawner" type="0x564A" from="heroes" sha="e181c70b" -->
  <Object id="Insurgent Rebel Commander" type="0x4263">
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>65</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/snake_queen_hit</HitSound>
    <DeathSound>monster/snake_queen_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>140</Size>
    <MaxHitPoints>20000</MaxHitPoints>
    <Defense>40</Defense>
    <Quest />
    <Hero />
    <Level>20</Level>
    <TrackLoot />
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="Abandoned">500</RealmScore>
    <StasisImmune />
    <StunImmune />
    <PetrifyImmune />
    <Projectile id="0">
      <ObjectId>Bilgewater Cannonball Spike</ObjectId>
      <Damage>70</Damage>
      <Speed>0</Speed>
      <Size>120</Size>
      <LifetimeMS>6500</LifetimeMS>
      <Parametric />
      <Magnitude>5.5</Magnitude>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Deadwater White Banana</ObjectId>
      <Damage>70</Damage>
      <Speed>60</Speed>
      <Size>110</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
    </Projectile>
    <Projectile id="2">
      <ObjectId>steamworks Fire Shield</ObjectId>
      <Damage>100</Damage>
      <Speed>70</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Insurgent Rebel Mechanic" type="0x4264" from="heroes" sha="313a6469" -->
  <!--@exalt Object id="Insurgent Rebel Sniper" type="0x4265" from="heroes" sha="f2938d3a" -->
  <!--@exalt Object id="Insurgent Rebel Brawler" type="0x4266" from="heroes" sha="d9fd2b94" -->
  <!--@exalt Object id="Shady Sect Spawner" type="0x5691" from="heroes" sha="18ff2778" -->
  <Object id="Shady Sect Leader" type="0x5dcf">
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>55</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/lizard_god_hit</HitSound>
    <DeathSound>monster/lizard_god_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>100</Size>
    <MaxHitPoints>18000</MaxHitPoints>
    <Defense>15</Defense>
    <Quest />
    <Hero />
    <Level>20</Level>
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <TrackLoot />
    <RealmScore biome="DeadChurch">500</RealmScore>
    <StasisImmune />
    <Projectile id="0">
      <ObjectId>Septavius Projectile</ObjectId>
      <Damage>80</Damage>
      <Speed>35</Speed>
      <Size>115</Size>
      <LifetimeMS>5000</LifetimeMS>
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Storm Swirl</ObjectId>
      <Damage>50</Damage>
      <Speed>50</Speed>
      <Size>110</Size>
      <LifetimeMS>3000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <ConditionEffect duration="1">Curse</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Shady Sect Follower" type="0x5dd6" from="heroes" sha="aa71a0a8" -->
  <!--@exalt Object id="Shady Sect Spirit" type="0x5216" from="heroes" sha="4fe98d41" -->
  <Object id="Alpha Werewolf" type="0x5dcc">
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>81</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/demons_hit</HitSound>
    <DeathSound>monster/cyclops_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <MaxHitPoints>15000</MaxHitPoints>
    <Defense>35</Defense>
    <Quest />
    <Level>20</Level>
    <Hero />
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="HauntedHallows">500</RealmScore>
    <TrackLoot />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <Projectile id="0">
      <ObjectId>White Cross Slash</ObjectId>
      <Damage>60</Damage>
      <Speed>40</Speed>
      <Size>85</Size>
      <LifetimeMS>2500</LifetimeMS>
      <PassesCover />
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Basilisk Claw</ObjectId>
      <Damage>60</Damage>
      <Speed>60</Speed>
      <Size>100</Size>
      <LifetimeMS>1500</LifetimeMS>
      <MultiHit />
      <PassesCover />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>SulfW Black Thorn</ObjectId>
      <Damage>70</Damage>
      <Speed>80</Speed>
      <Size>130</Size>
      <LifetimeMS>1000</LifetimeMS>
      <MultiHit />
      <PassesCover />
      <FaceDir />
      <Amplitude>1.1</Amplitude>
      <Frequency>0.5</Frequency>
    </Projectile>
    <Projectile id="3">
      <ObjectId>SulfW Black Thorn</ObjectId>
      <Damage>70</Damage>
      <Speed>60</Speed>
      <Size>120</Size>
      <LifetimeMS>1000</LifetimeMS>
      <MultiHit />
      <PassesCover />
      <FaceDir />
      <Amplitude>0.9</Amplitude>
      <Frequency>0.5</Frequency>
    </Projectile>
    <Projectile id="4">
      <ObjectId>SulfW Black Thorn</ObjectId>
      <Damage>70</Damage>
      <Speed>40</Speed>
      <Size>110</Size>
      <LifetimeMS>1000</LifetimeMS>
      <MultiHit />
      <PassesCover />
      <FaceDir />
      <Amplitude>0.7</Amplitude>
      <Frequency>0.5</Frequency>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Beta Werewolf" type="0x5dcd" from="heroes" sha="75caad0b" -->
  <!--@exalt Object id="Gamma Werewolf" type="0x5dce" from="heroes" sha="72e9dfdf" -->
  <!--@exalt Object id="Illegal Animal Merchant Spawner" type="0x563A" from="heroes" sha="a7dc7bb5" -->
  <Object id="Illegal Animal Merchant" type="0x5dd7">
    <DisplayId>Animal Merchant</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>48</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/lizard_god_hit</HitSound>
    <DeathSound>monster/lizard_god_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>110</Size>
    <MaxHitPoints>5000</MaxHitPoints>
    <Defense>0</Defense>
    <Quest />
    <Hero />
    <Level>20</Level>
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="ShipWreck">500</RealmScore>
    <TrackLoot />
    <StasisImmune />
    <AlwaysPositiveHealth />
    <Projectile id="0">
      <ObjectId>Interregnum Flail 1</ObjectId>
      <Damage>60</Damage>
      <Speed>60</Speed>
      <Size>100</Size>
      <LifetimeMS>1340</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Interregnum Flail 2</ObjectId>
      <Damage>60</Damage>
      <Speed>45</Speed>
      <Size>100</Size>
      <LifetimeMS>1340</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>Interregnum Flail 2</ObjectId>
      <Damage>60</Damage>
      <Speed>30</Speed>
      <Size>100</Size>
      <LifetimeMS>1340</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>Interregnum Flail 2</ObjectId>
      <Damage>60</Damage>
      <Speed>15</Speed>
      <Size>100</Size>
      <LifetimeMS>1340</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Illegal Animal Cage" type="0x5dd2" from="heroes" sha="9d7c37b9" -->
  <!--@exalt Object id="Illegal Animal Parrot" type="0x5dd3" from="heroes" sha="1fcfef9e" -->
  <Object id="Illegal Animal Monkey" type="0x5dd4">
    <DisplayId>Criminal Monkey</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>50</Index>
    </AnimatedTexture>
    <HitSound>monster/lizard_god_hit</HitSound>
    <DeathSound>monster/ogres_death</DeathSound>
    <Size>110</Size>
    <MaxHitPoints>8000</MaxHitPoints>
    <Defense>15</Defense>
    <Exp>40</Exp>
    <BXP>200</BXP>
    <StasisImmune />
    <Projectile id="0">
      <ObjectId>Deadwater Banana</ObjectId>
      <Damage>90</Damage>
      <Speed>60</Speed>
      <Size>110</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="3">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <Object id="Illegal Animal Tiger" type="0x5dd5">
    <DisplayId>Fraudulent Tiger</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>49</Index>
    </AnimatedTexture>
    <HitSound>monster/dragons_hit</HitSound>
    <DeathSound>monster/dragons_death</DeathSound>
    <Size>120</Size>
    <MaxHitPoints>12000</MaxHitPoints>
    <Defense>30</Defense>
    <Exp>40</Exp>
    <BXP>200</BXP>
    <StasisImmune />
    <Projectile id="0">
      <ObjectId>HellHoundAttack</ObjectId>
      <Damage>100</Damage>
      <Speed>100</Speed>
      <Size>90</Size>
      <LifetimeMS>840</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Basilisk Claw</ObjectId>
      <Damage>60</Damage>
      <Speed>60</Speed>
      <Size>100</Size>
      <LifetimeMS>1000</LifetimeMS>
      <ArmorPiercing />
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>Great Basilisk Wave</ObjectId>
      <Damage>80</Damage>
      <Speed>80</Speed>
      <Size>110</Size>
      <LifetimeMS>1000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="2">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <!--@exalt Object id="Illegal Animal Anchor" type="0x5dd8" from="heroes" sha="76193e83" -->
  <!--@exalt Object id="Pirate's Tavern Spawner" type="0x563B" from="heroes" sha="98075ea6" -->
  <Object id="Pirate's Tavern Washed Captain" type="0x86c3">
    <DisplayId>Washed-Up Captain</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>82</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/pirates_hit</HitSound>
    <DeathSound>monster/pirates_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>100</Size>
    <MaxHitPoints>16000</MaxHitPoints>
    <Defense>15</Defense>
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="ShipWreck">500</RealmScore>
    <TrackLoot />
    <Level>20</Level>
    <Quest />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <Projectile id="0">
      <ObjectId>Pirate Cannon Bullet</ObjectId>
      <Damage>80</Damage>
      <Speed>65</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Pirate King Sword</ObjectId>
      <Damage>65</Damage>
      <Speed>45</Speed>
      <Size>110</Size>
      <LifetimeMS>1400</LifetimeMS>
      <ArmorPiercing />
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Pirate's Tavern Bartender" type="0x86c4" from="heroes" sha="97d86f66" -->
  <!--@exalt Object id="Pirate's Tavern Drunk Sailor" type="0x86c5" from="heroes" sha="4b95ba51" -->
  <!--@exalt Object id="Pirate's Tavern Piano" type="0x86c6" from="heroes" sha="cd0df0f2" -->
  <Object id="Eternal Tormentor" type="0x870d">
    <DisplayId>Eternal Tormentor</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>67</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/abyss_brutes_hit</HitSound>
    <DeathSound>monster/abyss_demons_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <MaxHitPoints>15000</MaxHitPoints>
    <Defense>20</Defense>
    <Quest />
    <Hero />
    <StasisImmune />
    <Level>20</Level>
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="RisenHell">500</RealmScore>
    <TrackLoot />
    <Projectile id="0">
      <ObjectId>Interregnum Flail 1</ObjectId>
      <Damage>50</Damage>
      <Speed>60</Speed>
      <Size>150</Size>
      <LifetimeMS>6000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <PassesCover />
      <CircleTurnAngle>70</CircleTurnAngle>
      <CircleTurnDelay>1800</CircleTurnDelay>
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Interregnum Flail 2</ObjectId>
      <Damage>30</Damage>
      <Speed>45</Speed>
      <Size>140</Size>
      <LifetimeMS>6000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <PassesCover />
      <CircleTurnAngle>70</CircleTurnAngle>
      <CircleTurnDelay>1800</CircleTurnDelay>
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>Interregnum Flail 2</ObjectId>
      <Damage>30</Damage>
      <Speed>30</Speed>
      <Size>140</Size>
      <LifetimeMS>6000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <PassesCover />
      <CircleTurnAngle>70</CircleTurnAngle>
      <CircleTurnDelay>1800</CircleTurnDelay>
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>Interregnum Flail 2</ObjectId>
      <Damage>30</Damage>
      <Speed>15</Speed>
      <Size>140</Size>
      <LifetimeMS>6000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <PassesCover />
      <CircleTurnAngle>70</CircleTurnAngle>
      <CircleTurnDelay>1800</CircleTurnDelay>
      <ConditionEffect duration="2">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="4">
      <ObjectId>Accursed Stone Spear</ObjectId>
      <Damage>100</Damage>
      <Speed>45</Speed>
      <Size>115</Size>
      <LifetimeMS>2000</LifetimeMS>
      <Amplitude>1.5</Amplitude>
      <Frequency>1</Frequency>
    </Projectile>
    <Projectile id="5">
      <ObjectId>Accursed Stone Spear</ObjectId>
      <Damage>100</Damage>
      <Speed>45</Speed>
      <Size>115</Size>
      <LifetimeMS>2000</LifetimeMS>
      <Amplitude>2</Amplitude>
      <Frequency>1</Frequency>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Tortured Soul" type="0x870e" from="heroes" sha="b9c98847" -->
  <!--@exalt Object id="Giant Critter Spawner" type="0x563D" from="heroes" sha="a86dca88" -->
  <!--@exalt Object id="Giant Critter Brood" type="0x86b1" from="heroes" sha="f6434beb" -->
  <!--@exalt Object id="Giant Critter Egg" type="0x86b2" from="heroes" sha="c8977297" -->
  <!--@exalt Object id="Giant Critter Egg Cracked" type="0x266E" from="heroes" sha="9f34722f" -->
  <!--@exalt Object id="Giant Critter Small Insect" type="0x86b8" from="heroes" sha="6aaca685" -->
  <Object id="Giant Critter Medium Insect" type="0x86b3">
    <DisplayId>Medium Critter</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>61</Index>
    </AnimatedTexture>
    <HitSound>monster/spiders_hit</HitSound>
    <DeathSound>monster/spiders_death</DeathSound>
    <Size>120</Size>
    <MaxHitPoints>5000</MaxHitPoints>
    <Defense>20</Defense>
    <StasisImmune />
    <StunImmune />
    <PetrifyImmune />
    <Exp>0</Exp>
    <Projectile id="0">
      <ObjectId>Oryx Sword Attack</ObjectId>
      <Damage>140</Damage>
      <Speed>60</Speed>
      <Size>120</Size>
      <LifetimeMS>1500</LifetimeMS>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
      <MultiHit />
    </Projectile>
  </Object>
  <Object id="Giant Critter Large Insect" type="0x86b4">
    <DisplayId>Giant Critter</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>62</Index>
    </AnimatedTexture>
    <HitSound>monster/spiders_hit</HitSound>
    <DeathSound>monster/spiders_death</DeathSound>
    <Size>160</Size>
    <MaxHitPoints>20000</MaxHitPoints>
    <Defense>40</Defense>
    <StasisImmune />
    <StunImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <Exp>0</Exp>
    <Projectile id="0">
      <ObjectId>Web Star</ObjectId>
      <Damage>100</Damage>
      <Speed>50</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Oryx Sword Attack</ObjectId>
      <Damage>150</Damage>
      <Speed>65</Speed>
      <Size>130</Size>
      <LifetimeMS>1500</LifetimeMS>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
      <MultiHit />
    </Projectile>
  </Object>
  <!--@exalt Object id="Infernal Ironsmith Spawner" type="0x5637" from="heroes" sha="692811a0" -->
  <Object id="Infernal Ironsmith" type="0x86ac">
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>57</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/abyss_brutes_hit</HitSound>
    <DeathSound>monster/abyss_brutes_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>150</Size>
    <MaxHitPoints>12000</MaxHitPoints>
    <Defense>20</Defense>
    <Quest />
    <Level>20</Level>
    <StasisImmune />
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="RisenHell">500</RealmScore>
    <TrackLoot />
    <Projectile id="0">
      <ObjectId>Abyss Hammer Projectile</ObjectId>
      <Damage>90</Damage>
      <Speed>40</Speed>
      <Size>120</Size>
      <LifetimeMS>3000</LifetimeMS>
      <Boomerang />
      <ConditionEffect duration="2">Curse</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <Object id="Infernal Ironsmith Anvil" type="0x86b7">
    <DisplayId>Infernal Anvil</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>56</Index>
    </AnimatedTexture>
    <Size>140</Size>
    <NoMiniMap />
    <Invincible />
    <Projectile id="0">
      <ObjectId>Rainbow Sprite Star</ObjectId>
      <Damage>70</Damage>
      <Speed>50</Speed>
      <Size>150</Size>
      <LifetimeMS>5000</LifetimeMS>
      <Acceleration>-25</Acceleration>
      <AccelerationDelay>300</AccelerationDelay>
      <SpeedClamp>15</SpeedClamp>
      <ArmorPiercing />
      <MultiHit />
    </Projectile>
  </Object>
  <Object id="Infernal Ironsmith Sword" type="0x86ad">
    <DisplayId>Infernal Sword</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>58</Index>
    </AnimatedTexture>
    <HitSound>monster/stone_walls_death</HitSound>
    <DeathSound>monster/flaming_skulls_death</DeathSound>
    <Size>130</Size>
    <MaxHitPoints>7500</MaxHitPoints>
    <Defense>10</Defense>
    <StasisImmune />
    <StunImmune />
    <PetrifyImmune />
    <Exp>40</Exp>
    <BXP>200</BXP>
    <Projectile id="0">
      <ObjectId>Cyan Cross Slash</ObjectId>
      <Damage>100</Damage>
      <Speed>50</Speed>
      <Size>150</Size>
      <LifetimeMS>1400</LifetimeMS>
      <Amplitude>0.6</Amplitude>
      <Frequency>0.75</Frequency>
      <MultiHit />
    </Projectile>
    <Projectile id="1">
      <ObjectId>LOD White Shot</ObjectId>
      <Damage>80</Damage>
      <Speed>40</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ArmorPiercing />
      <Boomerang />
    </Projectile>
  </Object>
  <Object id="Infernal Ironsmith Axe" type="0x86ae">
    <DisplayId>Infernal Axe</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>59</Index>
    </AnimatedTexture>
    <HitSound>monster/stone_walls_death</HitSound>
    <DeathSound>monster/flaming_skulls_death</DeathSound>
    <Size>130</Size>
    <MaxHitPoints>7500</MaxHitPoints>
    <Defense>10</Defense>
    <StasisImmune />
    <StunImmune />
    <PetrifyImmune />
    <Exp>40</Exp>
    <BXP>200</BXP>
    <Projectile id="0">
      <ObjectId>O3 White Bolt</ObjectId>
      <Damage>120</Damage>
      <Speed>40</Speed>
      <Size>100</Size>
      <LifetimeMS>1200</LifetimeMS>
    </Projectile>
  </Object>
  <Object id="Infernal Ironsmith Spear" type="0x86af">
    <DisplayId>Infernal Spear</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>60</Index>
    </AnimatedTexture>
    <HitSound>monster/stone_walls_death</HitSound>
    <DeathSound>monster/flaming_skulls_death</DeathSound>
    <Size>130</Size>
    <MaxHitPoints>7500</MaxHitPoints>
    <Defense>10</Defense>
    <StasisImmune />
    <StunImmune />
    <PetrifyImmune />
    <Exp>40</Exp>
    <BXP>200</BXP>
    <Projectile id="0">
      <ObjectId>O3 White Stab</ObjectId>
      <Damage>70</Damage>
      <Speed>70</Speed>
      <Size>110</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <ConditionEffect duration="2">Exposed</ConditionEffect>
    </Projectile>
  </Object>
  <!--@exalt Object id="Demonic Effigy Spawner" type="0x5638" from="heroes" sha="ca6bb200" -->
  <Object id="Demonic Effigy" type="0x86f7">
    <DisplayId>Demonic Effigy</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>66</Index>
    </AnimatedTexture>
    <Color>0xD50065</Color>
    <MinimapIcon piece="Miniboss" />
    <HitSound>monster/stone_walls_hit</HitSound>
    <DeathSound>monster/stone_walls_hit</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>150</Size>
    <MaxHitPoints>9000</MaxHitPoints>
    <Defense>0</Defense>
    <KeepDamageRecord />
    <Quest />
    <Hero />
    <Level>20</Level>
    <Exp>2500</Exp>
    <BXP>12500</BXP>
    <RealmScore biome="RisenHell">500</RealmScore>
    <TrackLoot />
    <Projectile id="0">
      <ObjectId>Idol Blast</ObjectId>
      <Speed>65</Speed>
      <Damage>110</Damage>
      <LifetimeMS>2000</LifetimeMS>
      <Size>140</Size>
      <MultiHit />
      <ConditionEffect duration="2">Silenced</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="10" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <Object id="Demonic Effigy Target" type="0x86d5">
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>66</Index>
    </AnimatedTexture>
    <Size>-1</Size>
    <NoMiniMap />
    <NoCollisionWhenMovement />
    <ShadowSize>0</ShadowSize>
  </Object>
  <!--@exalt Object id="Demonic Effigy Worshipper" type="0x86da" from="heroes" sha="a99e5cf9" -->
  <!--@exalt Object id="Legion Novice Mage" type="0xD410" from="heroes" sha="eb3b8fea" -->
  <!--@exalt Object id="Legion Novice Hunter" type="0xD411" from="heroes" sha="070b5da8" -->
  <!--@exalt Object id="Legion Novice Guard" type="0xD412" from="heroes" sha="dd44a165" -->
  <!--@exalt Object id="Legion Surveyor" type="0xD413" from="heroes" sha="93fba8b3" -->
  <!--@exalt Object id="Legion Survey Camp Spawner" type="0xD414" from="heroes" sha="08d99c12" -->
  <!--@exalt Object id="Legion Guard" type="0xD430" from="heroes" sha="67dcbcba" -->
  <!--@exalt Object id="Legion Knight Enemy" type="0xD431" from="heroes" sha="84c0dd60" -->
  <!--@exalt Object id="Legion Spearman" type="0xD432" from="heroes" sha="5fc9a6f0" -->
  <!--@exalt Object id="Legion Guard Captain" type="0xD433" from="heroes" sha="78ee24a2" -->
  <!--@exalt Object id="Legion Hunter" type="0xD434" from="heroes" sha="18db2ad4" -->
  <!--@exalt Object id="Legion Scout" type="0xD435" from="heroes" sha="5216b1ce" -->
  <!--@exalt Object id="Legion Shinobi" type="0xD436" from="heroes" sha="6a365bf7" -->
  <!--@exalt Object id="Legion Scout Master" type="0xD437" from="heroes" sha="1bb4aebb" -->
  <!--@exalt Object id="Legion Mage" type="0xD438" from="heroes" sha="c3c8e0c8" -->
  <!--@exalt Object id="Legion Researcher" type="0xD439" from="heroes" sha="1d80a4f1" -->
  <!--@exalt Object id="Legion Arcanist" type="0xD43A" from="heroes" sha="575a7956" -->
  <!--@exalt Object id="Legion Excavator" type="0xD43B" from="heroes" sha="fecca986" -->
  <!--@exalt Object id="Legion Veteran Guard" type="0xD417" from="heroes" sha="2c3c8813" -->
  <!--@exalt Object id="Legion Veteran Knight" type="0xD415" from="heroes" sha="fb01403b" -->
  <!--@exalt Object id="Legion Veteran Spearman" type="0xD416" from="heroes" sha="4087ee4d" -->
  <!--@exalt Object id="Legion Watchmaster" type="0xD418" from="heroes" sha="2ae24803" -->
  <!--@exalt Object id="Legion Watchtower Spawner" type="0xD419" from="heroes" sha="67252279" -->
  <!--@exalt Object id="Legion Veteran Hunter" type="0xD41A" from="heroes" sha="fb479bfe" -->
  <!--@exalt Object id="Legion Veteran Scout" type="0xD41B" from="heroes" sha="a14c0871" -->
  <!--@exalt Object id="Legion Veteran Shinobi" type="0xD41C" from="heroes" sha="644047d4" -->
  <!--@exalt Object id="Legion Lead Strategist" type="0xD41D" from="heroes" sha="074954fd" -->
  <!--@exalt Object id="Legion Strategy Center Spawner" type="0xD41E" from="heroes" sha="c914e43b" -->
  <!--@exalt Object id="Legion Ballista Turret Strategy Center" type="0xD41F" from="heroes" sha="13bcd33b" -->
  <!--@exalt Object id="Legion Veteran Mage" type="0xD420" from="heroes" sha="f69ac202" -->
  <!--@exalt Object id="Legion Veteran Researcher" type="0xD421" from="heroes" sha="d6f9ae43" -->
  <!--@exalt Object id="Legion Veteran Arcanist" type="0xD422" from="heroes" sha="beff2926" -->
  <!--@exalt Object id="Legion Ballista Turret Research Base" type="0xD423" from="heroes" sha="8c9370eb" -->
  <!--@exalt Object id="Legion Head Researcher" type="0xD424" from="heroes" sha="0fe7c26c" -->
  <!--@exalt Object id="Legion Research Base Spawner" type="0xD425" from="heroes" sha="95020349" -->
  <!--@exalt Object id="Legion Guard Checkpoint Spawner" type="0xD43C" from="heroes" sha="37ff71b1" -->
  <!--@exalt Object id="Legion Scouting Party Spawner" type="0xD43D" from="heroes" sha="db53caf0" -->
  <!--@exalt Object id="Legion Excavation Site Spawner" type="0xD43E" from="heroes" sha="90d082dc" -->
  <!--@exalt Object id="Legion Barrels" type="0x79b5" from="heroes" sha="4e0ed9b3" -->
  <!--@exalt Object id="Legion Boxes" type="0x79b6" from="heroes" sha="0b8569f8" -->
  <!--@exalt Object id="Legion Shelves" type="0x79bb" from="heroes" sha="a708a9be" -->
  <!--@exalt Object id="Legion Arrow Barrel" type="0x79bc" from="heroes" sha="1e7fa394" -->
  <!--@exalt Object id="Legion Bow Rack" type="0x79bd" from="heroes" sha="5e329788" -->
  <!--@exalt Object id="Legion Target" type="0x79bf" from="heroes" sha="31263a4b" -->
  <!--@exalt Object id="Legion Desk" type="0x79d1" from="heroes" sha="883779b1" -->
  <!--@exalt Object id="Legion Papers" type="0x79d2" from="heroes" sha="602bf961" -->
  <!--@exalt Object id="Legion Potions" type="0x79d3" from="heroes" sha="b4ef531a" -->
  <!--@exalt Object id="Legion Test Tube" type="0x79d5" from="heroes" sha="fa92c787" -->
  <!--@exalt Object id="Legion Log Wall" type="0x79d8" from="heroes" sha="f7c9ebc1" -->
  <!--@exalt Object id="Legion Stone Wall" type="0x79d9" from="heroes" sha="35936592" -->
  <!--@exalt Object id="Legion Brick Wall" type="0x79da" from="heroes" sha="dc7b8aca" -->
  <!--@exalt Object id="Legion Hybrid Wall" type="0x79db" from="heroes" sha="c8fea867" -->
  <!--@exalt Object id="Legion Areablocker" type="0x79dd" from="heroes" sha="78640daa" -->
  <!--@exalt Object id="Accursed Stone Spear" type="0x82c7" from="theShattersObjects" sha="017d9ed4" -->
  <!--@exalt Object id="Flame Vortex" type="0x82b5" from="theShattersObjects" sha="fe6d900c" -->
  <!--@exalt Object id="Gold Eighth Note" type="0x81e2" from="theShattersObjects" sha="a3a83f84" -->
  <!--@exalt Object id="Great Basilisk Wave" type="0x3684" from="secludedThicketObjects" sha="4e0ce39b" -->
  <!--@exalt Object id="Legion Arcanist Proj" type="0xA3DA" from="projectiles" sha="d7b7ac84" -->
  <!--@exalt Object id="Legion Excavator Proj" type="0xA3DE" from="projectiles" sha="cd80b9c2" -->
  <!--@exalt Object id="Legion Excavator Proj2" type="0x79df" from="projectiles" sha="25b30539" -->
  <!--@exalt Object id="Legion Guard Captain Proj" type="0xA3DC" from="projectiles" sha="554d9439" -->
  <!--@exalt Object id="Legion Guard Proj" type="0xA3D2" from="projectiles" sha="c002b54a" -->
  <!--@exalt Object id="Legion Head Researcher Proj" type="0xA3E1" from="projectiles" sha="0efdb61f" -->
  <!--@exalt Object id="Legion Hunter Proj" type="0xA3D5" from="projectiles" sha="c0d3e7b1" -->
  <!--@exalt Object id="Legion Knight Proj" type="0xA3D3" from="projectiles" sha="4b0bb564" -->
  <!--@exalt Object id="Legion Lead Strategist Proj" type="0xA3E0" from="projectiles" sha="e91fec0f" -->
  <!--@exalt Object id="Legion Lead Strategist Proj2" type="0x79e3" from="projectiles" sha="31519296" -->
  <!--@exalt Object id="Legion Lead Strategist Proj3" type="0x79e2" from="projectiles" sha="542d1783" -->
  <!--@exalt Object id="Legion Mage Proj" type="0xA3D8" from="projectiles" sha="f14f9c65" -->
  <!--@exalt Object id="Legion Researcher Proj" type="0xA3D9" from="projectiles" sha="0bc46afc" -->
  <!--@exalt Object id="Legion Scout Master Proj" type="0xA3DD" from="projectiles" sha="d7b74395" -->
  <!--@exalt Object id="Legion Scout Proj" type="0xA3D6" from="projectiles" sha="faf149f5" -->
  <!--@exalt Object id="Legion Shinobi Proj" type="0xA3D7" from="projectiles" sha="8c3fb115" -->
  <!--@exalt Object id="Legion Spearman Proj" type="0xA3D4" from="projectiles" sha="c4ce8cfb" -->
  <!--@exalt Object id="Legion Surveyor Proj" type="0xA3DB" from="projectiles" sha="a71f8292" -->
  <!--@exalt Object id="Legion Surveyor Proj2" type="0x79de" from="projectiles" sha="d1c2e36c" -->
  <!--@exalt Object id="Legion Watch Master Proj" type="0xA3DF" from="projectiles" sha="da86e981" -->
  <!--@exalt Object id="Shatters Sentinel Wave 1" type="0xb664" from="theShattersObjects" sha="f2f05faf" -->
  <!--@exalt Object id="Skeleton Attack" type="0x212c" from="projectiles" sha="c797df24" -->
  <!--@exalt Object id="Storm Swirl" type="0x369e" from="secludedThicketObjects" sha="2b74a67c" -->
  <!--@exalt Object id="SulfW Black Thorn" type="0x6615" from="wetlandsObjects" sha="e557d9e6" -->
  <!--@exalt Object id="Venom Blob" type="0x25f4" from="epicspiderDen" sha="654ed8ed" -->
  <!--@exalt Object id="Villager Silver Sword" type="0x81e9" from="theShattersObjects" sha="17d8eba3" -->
</Objects>
<!-- Last modified by raymond at 7:11 PM EST December 10th, 2026 -->
