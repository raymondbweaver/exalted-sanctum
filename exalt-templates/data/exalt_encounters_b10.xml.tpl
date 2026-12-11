<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <!--@exalt Object id="The Lich King" type="0x8718" from="encounters" sha="953406f1" -->
  <!--@exalt Object id="Bone Tower 1" type="0x8719" from="encounters" sha="8b43fc34" -->
  <!--@exalt Object id="Bone Tower 2" type="0x871c" from="encounters" sha="ac54e94f" -->
  <!--@exalt Object id="Bone Tower 3" type="0x871d" from="encounters" sha="2bf589bf" -->
  <!--@exalt Object id="Resurrected Corpse" type="0x871a" from="encounters" sha="f8d3c6df" -->
  <!--@exalt Object id="Lich King Grave" type="0x871b" from="encounters" sha="0d630537" -->
  <!--@exalt Object id="The Lich King Anchor" type="0x871e" from="encounters" sha="63f5249e" -->
  <!--@exalt Object id="Well of Souls" type="0x869c" from="encounters" sha="697c73d7" -->
  <!--@exalt Object id="Well of Souls Soul" type="0x869d" from="encounters" sha="09ddb9ac" -->
  <!--@exalt Object id="Well of Souls Skeleton" type="0x869e" from="encounters" sha="72cb8b67" -->
  <!--@exalt Object id="Crab Sovereign" type="0xc780" from="encounters" sha="84a8c6a6" -->
  <!--@exalt Object id="Royal Crab" type="0xc781" from="encounters" sha="eaa4b228" -->
  <!--@exalt Object id="Eye of the Storm" type="0xc757" from="encounters" sha="5d175573" -->
  <!--@exalt Object id="Eye of the Storm Tornado" type="0xc759" from="encounters" sha="5b0bf46d" -->
  <!--@exalt Object id="Eye of the Storm Lightning" type="0xc7ae" from="encounters" sha="b09566f9" -->
  <!--@exalt Object id="Eye of the Storm Particles 1" type="0x5711" from="encounters" sha="883f092e" -->
  <!--@exalt Object id="Eye of the Storm Particles 2" type="0x5710" from="encounters" sha="5c5636fe" -->
  <!--@exalt Object id="Eye of the Storm Particles 3" type="0x570f" from="encounters" sha="347f6bc1" -->
  <!--@exalt Object id="Possessed Pumpkin" type="0xc758" from="encounters" sha="0a6497f7" -->
  <Object id="Possessed Small Pumpkin" type="0xc75a">
    <Enemy />
    <Class>Character</Class>
    <DisplayId>Possessed Small Pumpkin</DisplayId>
    <AnimatedTexture>
      <File>UGCSetPieceChars16x16</File>
      <Index>10</Index>
    </AnimatedTexture>
      --&gt;
      <HitSound>monster/medusa_hit</HitSound>
    <DeathSound>monster/medusa_death</DeathSound>
    <Size>100</Size>
    <MaxHitPoints>9000</MaxHitPoints>
    <Defense>5</Defense>
    <Exp>40</Exp>
    <BXP>200</BXP>
    <Projectile id="0">
      <ObjectId>Avarice Projectile</ObjectId>
      <Damage>35</Damage>
      <Speed>55</Speed>
      <LifetimeMS>500</LifetimeMS>
      <ArmorPiercing />
    </Projectile>
  </Object>
  <!--@exalt Object id="Astral Rift" type="0xc775" from="encounters" sha="a70b4eaf" -->
  <!--@exalt Object id="Astral Rift Guard" type="0xc776" from="encounters" sha="bd06f633" -->
  <!--@exalt Object id="Astral Rift Beast" type="0xc777" from="encounters" sha="478c4d06" -->
  <!--@exalt Object id="Stygian Mirror" type="0xbb54" from="encounters" sha="ec179ebf" -->
  <!--@exalt Object id="Small Stygian Mirror" type="0xbb55" from="encounters" sha="59bf83b7" -->
  <!--@exalt Object id="Mirror Minion" type="0xbb5e" from="encounters" sha="b33ab840" -->
  <!--@exalt Object id="Mirror Blast" type="0xbb56" from="encounters" sha="c646db56" -->
  <!--@exalt Object id="Cold Soul" type="0xbb4f" from="encounters" sha="c2b86227" -->
  <!--@exalt Object id="Cold Cloud" type="0xbb50" from="encounters" sha="316b9574" -->
  <!--@exalt Object id="Cold Cloud Fake" type="0xbb51" from="encounters" sha="80e485aa" -->
  <!--@exalt Object id="Cold Trap" type="0xbb52" from="encounters" sha="98d4a644" -->
  <!--@exalt Object id="Big Barnacle" type="0xbb3a" from="encounters" sha="e88da1d5" -->
  <!--@exalt Object id="Barnacle Rock" type="0xbb3b" from="encounters" sha="c3172c29" -->
  <!--@exalt Object id="Artificial Slop" type="0xbb65" from="encounters" sha="c5cdffab" -->
  <!--@exalt Object id="Slop Emitter" type="0xbb6a" from="encounters" sha="c2b81fe0" -->
  <!--@exalt Object id="Slop Helper" type="0xbb66" from="encounters" sha="31316fc9" -->
  <!--@exalt Object id="Slop Glop" type="0xbb67" from="encounters" sha="6c4cfd6d" -->
  <!--@exalt Object id="World's Oyster" type="0x86ea" from="encounters" sha="0531fa08" -->
  <!--@exalt Object id="World's Pearl" type="0x86f2" from="encounters" sha="59b06543" -->
  <!--@exalt Object id="World's Oyster Coral Spawner" type="0x86f3" from="encounters" sha="9a28b020" -->
  <!--@exalt Object id="World's Oyster Coral Small" type="0x86f4" from="encounters" sha="27164bb1" -->
  <!--@exalt Object id="World's Oyster Coral Large" type="0x86f5" from="encounters" sha="2928e1d3" -->
  <Object id="Goblin Patriarch" type="0x86f6">
    <Enemy />
    <Class>Character</Class>
    <DisplayId>Goblin Patriarch</DisplayId>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>126</Index>
    </AnimatedTexture>
    <Portrait>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>126</Index>
      </AnimatedTexture>
    </Portrait>
    <HitSound>monster/goblins_hit</HitSound>
    <DeathSound>monster/goblins_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>140</Size>
    <ShadowSize>100</ShadowSize>
    <MaxHitPoints>65000</MaxHitPoints>
    <Defense>25</Defense>
    <Exp>25000</Exp>
    <BXP>75000</BXP>
    <Encounter terrain="Abandoned" aliveMax="1" />
    <Color>0x8F04A8</Color>
    <MinimapIcon piece="Boss" />
    <Hero />
    <Level>20</Level>
    <Quest />
    <HealthBarBoss />
    <God />
    <StasisImmune />
    <StunImmune />
    <PetrifyImmune />
    <AlwaysPositiveHealth />
    <KeepDamageRecord />
    <NoCollisionWhenMovement />
    <Labels>ENEMY,ENCOUNTER,QUEST,ADEPT_ENCOUNTER</Labels>
    <Projectile id="0">
      <ObjectId>EH Red Ball</ObjectId>
      <Damage>60</Damage>
      <Speed>55</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
      <Size>115</Size>
      <ConditionEffect duration="1.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Fire Spinner</ObjectId>
      <Damage>60</Damage>
      <Speed>50</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
      <Size>115</Size>
      <ConditionEffect duration="1.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>EH Yellow Ball</ObjectId>
      <Damage>60</Damage>
      <Speed>45</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
      <Size>115</Size>
      <ConditionEffect duration="1.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>EH Green Ball</ObjectId>
      <Damage>60</Damage>
      <Speed>55</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
      <Size>115</Size>
      <ConditionEffect duration="1.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="4">
      <ObjectId>Cyan Fairy Boomerang</ObjectId>
      <Damage>60</Damage>
      <Speed>50</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
      <Size>115</Size>
      <ConditionEffect duration="1.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="5">
      <ObjectId>EH Blue Ball</ObjectId>
      <Damage>60</Damage>
      <Speed>45</Speed>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
      <Size>115</Size>
      <ConditionEffect duration="1.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="6">
      <ObjectId>Red Star</ObjectId>
      <Damage>110</Damage>
      <Speed>60</Speed>
      <LifetimeMS>6000</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <Size>130</Size>
      <ConditionEffect duration="2">Hexed</ConditionEffect>
    </Projectile>
    <Projectile id="7">
      <ObjectId>Purple Star</ObjectId>
      <Damage>110</Damage>
      <Speed>60</Speed>
      <LifetimeMS>6000</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <Size>130</Size>
      <ConditionEffect duration="2">Hexed</ConditionEffect>
    </Projectile>
    <Projectile id="8">
      <ObjectId>Green Star</ObjectId>
      <Damage>110</Damage>
      <Speed>60</Speed>
      <LifetimeMS>6000</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <Size>130</Size>
      <ConditionEffect duration="2">Hexed</ConditionEffect>
    </Projectile>
    <Projectile id="9">
      <ObjectId>Blue Star</ObjectId>
      <Damage>110</Damage>
      <Speed>60</Speed>
      <LifetimeMS>6000</LifetimeMS>
      <Boomerang />
      <MultiHit />
      <Size>130</Size>
      <ConditionEffect duration="2">Hexed</ConditionEffect>
    </Projectile>
    <Projectile id="10">
      <ObjectId>Rainbow Baller</ObjectId>
      <Damage>80</Damage>
      <Speed>55</Speed>
      <LifetimeMS>2500</LifetimeMS>
      <MultiHit />
      <Size>115</Size>
      <ConditionEffect duration="2">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="11">
      <ObjectId>Fireball</ObjectId>
      <Damage>60</Damage>
      <Speed>40</Speed>
      <LifetimeMS>5000</LifetimeMS>
      <Size>120</Size>
      <Boomerang />
      <MultiHit />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="12">
      <ObjectId>Rainbow Magic Star Super</ObjectId>
      <Damage>135</Damage>
      <Speed>20</Speed>
      <LifetimeMS>3000</LifetimeMS>
      <Size>125</Size>
      <MultiHit />
      <Acceleration>30</Acceleration>
      <AccelerationDelay>800</AccelerationDelay>
      <SpeedClamp>80</SpeedClamp>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">greenDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Goblin Patriarch Villager" type="0x86f8" from="encounters" sha="9ef96d23" -->
  <!--@exalt Object id="Goblin Patriarch Fire" type="0x86fd" from="encounters" sha="14b675ce" -->
  <!--@exalt Object id="Goblin Patriarch Bomb" type="0x8702" from="encounters" sha="ede313c6" -->
  <Object id="Bilgewater's Galleon" type="0x4ffb">
    <Enemy />
    <Class>Character</Class>
    <DisplayId>Bilgewater's Galleon</DisplayId>
    <AnimatedTexture>
      <File>Rookie_24x24</File>
      <Index>11</Index>
    </AnimatedTexture>
    <PerRealmMax>1</PerRealmMax>
    <HitSound>monster/stone_walls_death</HitSound>
    <DeathSound>monster/flaming_skulls_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>220</Size>
    <ShadowSize>100</ShadowSize>
    <MaxHitPoints>90000</MaxHitPoints>
    <Defense>70</Defense>
    <Exp>25000</Exp>
    <BXP>75000</BXP>
    <Encounter terrain="ShipWreck" aliveMax="1" />
    <Color>0x8F04A8</Color>
    <MinimapIcon piece="Boss" />
    <Flying />
    <Hero />
    <RealmScore>2000</RealmScore>
    <TrackLoot />
    <Level>20</Level>
    <Quest />
    <HealthBarBoss />
    <God />
    <StasisImmune />
    <StunImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <NoCollisionWhenMovement />
    <KeepDamageRecord />
    <AlwaysPositiveHealth />
    <Labels>ENEMY,ENCOUNTER,QUEST,ADEPT_ENCOUNTER</Labels>
    <Projectile id="0">
      <ObjectId>Cannonball</ObjectId>
      <Damage>100</Damage>
      <Speed>60</Speed>
      <Size>110</Size>
      <LifetimeMS>5000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="5">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Giant Cannonball</ObjectId>
      <Damage>140</Damage>
      <Speed>45</Speed>
      <Size>160</Size>
      <LifetimeMS>6650</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="1.5">Stunned</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>Bilgewater Cannonball Skull S</ObjectId>
      <Damage>100</Damage>
      <Speed>80</Speed>
      <Size>90</Size>
      <LifetimeMS>6700</LifetimeMS>
      <MultiHit />
      <Acceleration>-15</Acceleration>
      <AccelerationDelay>0</AccelerationDelay>
      <SpeedClamp>35</SpeedClamp>
      <ConditionEffect duration="3">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>O3 Battleaxe MRot</ObjectId>
      <Damage>80</Damage>
      <Speed>0</Speed>
      <Size>200</Size>
      <LifetimeMS>20000</LifetimeMS>
      <MultiHit />
      <Parametric />
      <Magnitude>15</Magnitude>
      <ArmorPiercing />
    </Projectile>
    <Projectile id="4">
      <ObjectId>Bilgewater Cannonball Skull Red</ObjectId>
      <Damage>160</Damage>
      <Speed>80</Speed>
      <Size>170</Size>
      <LifetimeMS>3800</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="4">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="5">
      <ObjectId>Bilgewater Cannonball Skull</ObjectId>
      <Damage>120</Damage>
      <Speed>80</Speed>
      <Size>150</Size>
      <LifetimeMS>3800</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="4">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="6">
      <ObjectId>MV Warning Projectile</ObjectId>
      <Damage>0</Damage>
      <Speed>85</Speed>
      <Size>200</Size>
      <LifetimeMS>3600</LifetimeMS>
      <MultiHit />
    </Projectile>
    <Effect cooldown="0.2" particle="SwirlingMist">XMLEffect</Effect>
    <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">redDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Galleon Shoot Helper A" type="0x518b" from="encounters" sha="70d64674" -->
  <!--@exalt Object id="Galleon Shoot Helper B" type="0x51b4" from="encounters" sha="4bcf68ac" -->
  <!--@exalt Object id="Galleon Parrot" type="0x420b" from="encounters" sha="f869b616" -->
  <!--@exalt Object id="Galleon Cannon Target" type="0x51ba" from="encounters" sha="be1b62a9" -->
  <!--@exalt Object id="Beached Cannon" type="0x421e" from="encounters" sha="e7b7632e" -->
  <!--@exalt Object id="Beached Cannon Ball" type="0x4222" from="encounters" sha="ffb3bc03" -->
  <!--@exalt Object id="Beached Cannon Explosion" type="0x4223" from="encounters" sha="7bfe1249" -->
  <!--@exalt Object id="Galleon Admiral" type="0x86a1" from="encounters" sha="66613393" -->
  <!--@exalt Object id="Bilgewater's Galleon Water Disperse" type="0x86e8" from="encounters" sha="286efa19" -->
  <!--@exalt Object id="Sentient Monolith" type="0x4227" from="encounters" sha="67cd7928" -->
  <!--@exalt Object id="Sentient Monolith Siphon 1" type="0x4228" from="encounters" sha="6d958c56" -->
  <!--@exalt Object id="Sentient Monolith Siphon 2" type="0x4229" from="encounters" sha="494d02df" -->
  <!--@exalt Object id="Sentient Monolith Siphon 3" type="0x422a" from="encounters" sha="fbc12dfe" -->
  <!--@exalt Object id="Sentient Monolith Siphon 4" type="0x424a" from="encounters" sha="e9263618" -->
  <!--@exalt Object id="Sentient Monolith Protector" type="0x424b" from="encounters" sha="91d980b5" -->
  <!--@exalt Object id="Sentient Monolith Giga Protector" type="0x5190" from="encounters" sha="0b71ee47" -->
  <!--@exalt Object id="Sentient Monolith Explosion" type="0x424c" from="encounters" sha="88dd178c" -->
  <!--@exalt Object id="Monolith Shoot Helper A" type="0x424d" from="encounters" sha="b78df7cf" -->
  <!--@exalt Object id="Monolith Shoot Helper B" type="0x4258" from="encounters" sha="89911cdb" -->
  <!--@exalt Object id="Monolith Laser Target" type="0x425a" from="encounters" sha="fdecb361" -->
  <!--@exalt Object id="Ravenous Rot" type="0x425e" from="encounters" sha="28f05bdb" -->
  <!--@exalt Object id="Ravenous Rot Cyst" type="0x425f" from="encounters" sha="1547e496" -->
  <!--@exalt Object id="Ravenous Rot Path" type="0x4260" from="encounters" sha="0acd0aac" -->
  <!--@exalt Object id="Ravenous Rot Overgrowth" type="0x4261" from="encounters" sha="f320a6b6" -->
  <!--@exalt Object id="Ravenous Rot Target" type="0x4262" from="encounters" sha="a37f9743" -->
  <Object id="Skeletal Centipede" type="0x86bd">
    <Enemy />
    <Class>Character</Class>
    <DisplayId>Skeletal Centipede</DisplayId>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>72</Index>
    </AnimatedTexture>
    <HitSound>monster/skeletons_hit</HitSound>
    <DeathSound>monster/skeletons_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>170</Size>
    <ShadowSize>100</ShadowSize>
    <MaxHitPoints>135000</MaxHitPoints>
    <Defense>50</Defense>
    <Exp>60000</Exp>
    <BXP>180000</BXP>
    <Encounter terrain="SanguineForest" aliveMax="1" />
    <Color>0x8F04A8</Color>
    <MinimapIcon piece="Boss" />
    <Hero />
    <RealmScore>3000</RealmScore>
    <TrackLoot />
    <Level>20</Level>
    <Quest />
    <HealthBarBoss />
    <God />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <SlowImmune />
    <StunImmune />
    <AlwaysPositiveHealth />
    <KeepDamageRecord />
    <Labels>ENEMY,ENCOUNTER,QUEST,VETERAN_ENCOUNTER</Labels>
    <Projectile id="0">
      <ObjectId>White Shard Bolt</ObjectId>
      <Damage>120</Damage>
      <Speed>80</Speed>
      <Size>150</Size>
      <LifetimeMS>2500</LifetimeMS>
      <ConditionEffect duration="4">Exposed</ConditionEffect>
      <MultiHit />
      <ArmorPiercing />
      <PassesCover />
    </Projectile>
    <Projectile id="1">
      <ObjectId>O3 White Big Missile</ObjectId>
      <Damage>180</Damage>
      <Speed>65</Speed>
      <Size>160</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <PassesCover />
    </Projectile>
    <Projectile id="2">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>130</Damage>
      <Speed>90</Speed>
      <Size>160</Size>
      <LifetimeMS>2200</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="2">Slowed</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">purpleDust</SoulboundDust>
  </Object>
  <Object id="Skeletal Centipede Regular Segment" type="0x86be">
    <DisplayId>Skeletal Centipede</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>75</Index>
    </AnimatedTexture>
    <HitSound>monster/skeletons_hit</HitSound>
    <DeathSound>monster/skeletons_death</DeathSound>
    <Size>130</Size>
    <Invincible />
  </Object>
  <Object id="Skeletal Centipede Segment A" type="0x86bf">
    <DisplayId>Skeletal Centipede</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>75</Index>
    </AnimatedTexture>
    <HitSound>monster/skeletons_hit</HitSound>
    <DeathSound>monster/skeletons_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <AlwaysPositiveHealth />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <MaxHitPoints>12000</MaxHitPoints>
    <Defense>30</Defense>
    <Exp>0</Exp>
    <BXP>0</BXP>
    <Projectile id="0">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>45</Speed>
      <Size>150</Size>
      <LifetimeMS>3500</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>55</Speed>
      <Size>140</Size>
      <LifetimeMS>2800</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>65</Speed>
      <Size>130</Size>
      <LifetimeMS>2400</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>75</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <Object id="Skeletal Centipede Segment B" type="0x86c0">
    <DisplayId>Skeletal Centipede</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>75</Index>
    </AnimatedTexture>
    <HitSound>monster/skeletons_hit</HitSound>
    <DeathSound>monster/skeletons_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <AlwaysPositiveHealth />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <MaxHitPoints>12000</MaxHitPoints>
    <Defense>30</Defense>
    <Exp>0</Exp>
    <BXP>0</BXP>
    <Projectile id="0">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>45</Speed>
      <Size>150</Size>
      <LifetimeMS>3500</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>55</Speed>
      <Size>140</Size>
      <LifetimeMS>2800</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>65</Speed>
      <Size>130</Size>
      <LifetimeMS>2400</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>75</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <Object id="Skeletal Centipede Segment C" type="0x86c1">
    <DisplayId>Skeletal Centipede</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>75</Index>
    </AnimatedTexture>
    <HitSound>monster/skeletons_hit</HitSound>
    <DeathSound>monster/skeletons_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <AlwaysPositiveHealth />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <MaxHitPoints>12000</MaxHitPoints>
    <Defense>30</Defense>
    <Exp>0</Exp>
    <BXP>0</BXP>
    <Projectile id="0">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>45</Speed>
      <Size>150</Size>
      <LifetimeMS>3500</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>55</Speed>
      <Size>140</Size>
      <LifetimeMS>2800</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>65</Speed>
      <Size>130</Size>
      <LifetimeMS>2400</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>HArcher ST Quiver Proj</ObjectId>
      <Damage>180</Damage>
      <Speed>75</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="0.5">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <Object id="Skeletal Centipede Tail" type="0x86c2">
    <DisplayId>Skeletal Centipede</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>78</Index>
    </AnimatedTexture>
    <HitSound>monster/skeletons_hit</HitSound>
    <DeathSound>monster/skeletons_death</DeathSound>
    <Size>130</Size>
    <Invincible />
    <Projectile id="0">
      <ObjectId>O3 White Wheel MRot</ObjectId>
      <Damage>160</Damage>
      <Speed>6</Speed>
      <Size>80</Size>
      <LifetimeMS>3000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="2">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <!--@exalt Object id="Skeletal Centipede Anchor" type="0x86cb" from="encounters" sha="ddf24303" -->
  <!--@exalt Object id="Aerial Warship" type="0xc783" from="encounters" sha="5c7b43e0" -->
  <!--@exalt Object id="Aerial Warship Anchor" type="0xc782" from="encounters" sha="b9856b6b" -->
  <!--@exalt Object id="Aerial Warship Bomb" type="0xc784" from="encounters" sha="bc884ea1" -->
  <!--@exalt Object id="Aerial Warship Crew" type="0xc785" from="encounters" sha="f8ad7d34" -->
  <!--@exalt Object id="Corrupted Bramblethorn" type="0xc786" from="encounters" sha="6f1aeb9c" -->
  <!--@exalt Object id="Corrupted Bramblethorn Thorn" type="0xc787" from="encounters" sha="2c5a1925" -->
  <!--@exalt Object id="Corrupted Bramblethorn Bud" type="0xc788" from="encounters" sha="8c8b833f" -->
  <!--@exalt Object id="Ancient Kaiju" type="0x86fe" from="encounters" sha="7ac8c96c" -->
  <!--@exalt Object id="Ancient Kaiju Explosion" type="0x8703" from="encounters" sha="6e9adf73" -->
  <Object id="Flying Behemoth" type="0x5108">
    <Enemy />
    <Class>Character</Class>
    <DisplayId>Flying Behemoth</DisplayId>
    <AnimatedTexture>
      <File>Rookie_24x24</File>
      <Index>6</Index>
    </AnimatedTexture>
    <HitSound>monster/dragons_hit</HitSound>
    <DeathSound>monster/dragons_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>160</Size>
    <ShadowSize>100</ShadowSize>
    <MaxHitPoints>120000</MaxHitPoints>
    <Defense>60</Defense>
    <Exp>60000</Exp>
    <BXP>180000</BXP>
    <Encounter terrain="Carboniferous" aliveMax="1" />
    <Color>0x8F04A8</Color>
    <MinimapIcon piece="Boss" />
    <PerRealmMax>1</PerRealmMax>
    <Flying />
    <RealmScore>3000</RealmScore>
    <TrackLoot />
    <Level>20</Level>
    <Quest />
    <HealthBarBoss />
    <God />
    <StasisImmune />
    <StunImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <DazedImmune />
    <AlwaysPositiveHealth />
    <KeepDamageRecord />
    <Labels>ENEMY,ENCOUNTER,QUEST,VETERAN_ENCOUNTER</Labels>
    <Projectile id="0">
      <ObjectId>Deadwater Bartholomew Feather</ObjectId>
      <Damage>140</Damage>
      <Speed>70</Speed>
      <Size>130</Size>
      <LifetimeMS>2900</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Colossal Dark Boomerang</ObjectId>
      <Damage>60</Damage>
      <Speed>5</Speed>
      <Size>90</Size>
      <LifetimeMS>6500</LifetimeMS>
      <Acceleration>-5</Acceleration>
      <AccelerationDelay>1000</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <ConditionEffect duration="4" target="1">Stasis</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>25</Speed>
      <Size>100</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>-15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>50</Speed>
      <Size>110</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>-15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="4">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>75</Speed>
      <Size>120</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>-15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="5">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>100</Speed>
      <Size>130</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>-15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="6">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>25</Speed>
      <Size>100</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="7">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>50</Speed>
      <Size>110</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="8">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>75</Speed>
      <Size>120</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="9">
      <ObjectId>SulfW Thornier Thorn</ObjectId>
      <Damage>90</Damage>
      <Speed>100</Speed>
      <Size>130</Size>
      <LifetimeMS>1600</LifetimeMS>
      <CircleTurnAngle>15</CircleTurnAngle>
      <CircleTurnDelay>800</CircleTurnDelay>
      <MultiHit />
      <ConditionEffect duration="2.5">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="10">
      <ObjectId>MV Warning Projectile</ObjectId>
      <Damage>0</Damage>
      <Speed>100</Speed>
      <Size>200</Size>
      <LifetimeMS>800</LifetimeMS>
      <MultiHit />
    </Projectile>
    <Projectile id="11">
      <ObjectId>MV Leaf Scythe</ObjectId>
      <Damage>65</Damage>
      <Speed>50</Speed>
      <Size>110</Size>
      <LifetimeMS>4000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="12">
      <ObjectId>LOD White Blast</ObjectId>
      <Damage>160</Damage>
      <Speed>65</Speed>
      <Size>125</Size>
      <LifetimeMS>3000</LifetimeMS>
      <MultiHit />
    </Projectile>
    <Projectile id="13">
      <ObjectId>LOD White Shot</ObjectId>
      <Damage>90</Damage>
      <Speed>30</Speed>
      <Size>110</Size>
      <LifetimeMS>5000</LifetimeMS>
      <ArmorPiercing />
      <Acceleration>10</Acceleration>
      <AccelerationDelay>500</AccelerationDelay>
      <SpeedClamp>55</SpeedClamp>
      <ConditionEffect duration="1.5">Sick</ConditionEffect>
    </Projectile>
    <Projectile id="14">
      <ObjectId>Corsair Crab Claw</ObjectId>
      <Damage>120</Damage>
      <Speed>55</Speed>
      <Size>250</Size>
      <LifetimeMS>4500</LifetimeMS>
      <ArmorPiercing />
      <Wavy />
      <Acceleration>-35</Acceleration>
      <AccelerationDelay>2000</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <ConditionEffect duration="1.6">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="15">
      <ObjectId>Corsair Crab Orb</ObjectId>
      <Damage>60</Damage>
      <Speed>55</Speed>
      <Size>130</Size>
      <LifetimeMS>4500</LifetimeMS>
      <ArmorPiercing />
      <Wavy />
      <Acceleration>-35</Acceleration>
      <AccelerationDelay>1500</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <ConditionEffect duration="1.6">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="16">
      <ObjectId>Corsair Crab Orb</ObjectId>
      <Damage>60</Damage>
      <Speed>55</Speed>
      <Size>130</Size>
      <LifetimeMS>4500</LifetimeMS>
      <ArmorPiercing />
      <Wavy />
      <Acceleration>-35</Acceleration>
      <AccelerationDelay>1000</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <ConditionEffect duration="1.6">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="17">
      <ObjectId>Corsair Crab Orb</ObjectId>
      <Damage>60</Damage>
      <Speed>55</Speed>
      <Size>130</Size>
      <LifetimeMS>4500</LifetimeMS>
      <ArmorPiercing />
      <Wavy />
      <Acceleration>-35</Acceleration>
      <AccelerationDelay>500</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
    </Projectile>
    <Projectile id="18">
      <ObjectId>Corsair Crab Orb</ObjectId>
      <Damage>60</Damage>
      <Speed>55</Speed>
      <Size>130</Size>
      <LifetimeMS>4500</LifetimeMS>
      <ArmorPiercing />
      <Wavy />
      <Acceleration>-35</Acceleration>
      <AccelerationDelay>0</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <ConditionEffect duration="1.6">Slowed</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="7" seasonalBonus="0.15">purpleDust</SoulboundDust>
  </Object>
  <!--@exalt Object id="Flying Behemoth Egg" type="0x513f" from="encounters" sha="251f753d" -->
  <!--@exalt Object id="Flying Behemoth Tornado" type="0x4225" from="encounters" sha="21b6f113" -->
  <!--@exalt Object id="Flying Behemoth Egg Helper" type="0x51b3" from="encounters" sha="a3526e60" -->
  <!--@exalt Object id="New Beer Encounter Spawner" type="0x566F" from="encounters" sha="9911dabe" -->
  <!--@exalt Object id="New Beer God" type="0x5670" from="encounters" sha="42dbf100" -->
  <!--@exalt Object id="New Beer God Slurp N" type="0x5671" from="encounters" sha="a02dd726" -->
  <!--@exalt Object id="New Beer God Slurp E" type="0x5672" from="encounters" sha="c8fbcb8e" -->
  <!--@exalt Object id="New Beer God Slurp S" type="0x5673" from="encounters" sha="058dceea" -->
  <!--@exalt Object id="New Beer God Slurp W" type="0x5674" from="encounters" sha="4937812c" -->
  <!--@exalt Object id="New Beer God Anchor N" type="0x5675" from="encounters" sha="3ae2af28" -->
  <!--@exalt Object id="New Beer God Anchor E" type="0x5676" from="encounters" sha="a8891af2" -->
  <!--@exalt Object id="New Beer God Anchor S" type="0x5677" from="encounters" sha="ae8221d3" -->
  <!--@exalt Object id="New Beer God Anchor W" type="0x5678" from="encounters" sha="d97504a8" -->
  <!--@exalt Object id="Air Elemental Bolt" type="0x6ff5" from="mountainTempleObject" sha="fdf99926" -->
  <!--@exalt Object id="Air Elemental missiles" type="0x6ff9" from="mountainTempleObject" sha="44997ec0" -->
  <!--@exalt Object id="Avatar Flame Wave" type="0x8742" from="encounters" sha="9cafe71b" -->
  <!--@exalt Object id="Beer Barrel" type="0x2118" from="projectiles" sha="955ccf00" -->
  <!--@exalt Object id="Beer Punch" type="0x3d67" from="projectiles" sha="0a51f41d" -->
  <!--@exalt Object id="BellaShot New" type="0x5c21" from="projectiles" sha="47d18ee3" -->
  <!--@exalt Object id="Blue Big Spinner" type="0x6565" from="crystalCaveObjects" sha="4f770463" -->
  <!--@exalt Object id="Blue Shard Bolt" type="0x272a" from="crystalCaveObjects" sha="abcd7a7b" -->
  <!--@exalt Object id="Blue Zombie Wave" type="0x213a" from="projectiles" sha="99605313" -->
  <!--@exalt Object id="CS Arrow" type="0xbb41" from="projectiles" sha="d0b93299" -->
  <!--@exalt Object id="CS Big Shard" type="0xbb17" from="projectiles" sha="36f811b1" -->
  <!--@exalt Object id="CS Bolt" type="0xbb47" from="projectiles" sha="ab5d8323" -->
  <!--@exalt Object id="CS Cutter" type="0xbb97" from="projectiles" sha="cdae4e77" -->
  <!--@exalt Object id="CS Small Shard" type="0xbb20" from="projectiles" sha="e35c5519" -->
  <!--@exalt Object id="CS Snowball" type="0xbb4d" from="projectiles" sha="6a194e91" -->
  <!--@exalt Object id="CS Spike" type="0xbb95" from="projectiles" sha="bff1ab46" -->
  <!--@exalt Object id="CS Spinner" type="0xbb96" from="projectiles" sha="734d3423" -->
  <!--@exalt Object id="CS Wind" type="0xbb98" from="projectiles" sha="9af3f41a" -->
  <!--@exalt Object id="Clockwise Light" type="0xbb58" from="projectiles" sha="ea82a4d7" -->
  <!--@exalt Object id="Colossal Dark Boomerang" type="0xb0d0" from="projectiles" sha="7ea340cc" -->
  <!--@exalt Object id="Counterclockwise Light" type="0xbb59" from="projectiles" sha="0aa77d1b" -->
  <!--@exalt Object id="Crystal Bolt" type="0x2731" from="crystalCaveObjects" sha="d3778d2f" -->
  <!--@exalt Object id="Crystal Large Missile Red" type="0xb69c" from="theShattersObjects" sha="b2a135d3" -->
  <!--@exalt Object id="Cultist Basaran Shot" type="0xb0f2" from="projectiles" sha="5074a01b" -->
  <!--@exalt Object id="Dust Cloud" type="0x70c6" from="ancientRuinsObjects" sha="00137b36" -->
  <!--@exalt Object id="EH Green Ball" type="0x443c" from="epicHiveObjects" sha="8667af99" -->
  <!--@exalt Object id="EH Red Ball" type="0x1aba" from="projectiles" sha="d9f9514f" -->
  <!--@exalt Object id="Ghost X" type="0x213c" from="projectiles" sha="c68349f1" -->
  <!--@exalt Object id="Great Basilisk Tooth" type="0x3685" from="secludedThicketObjects" sha="afb38b41" -->
  <!--@exalt Object id="Huge Light" type="0xbb5c" from="projectiles" sha="b5e52c6e" -->
  <!--@exalt Object id="KSW Blue Arrow" type="0xc49d" from="steamworksObjects" sha="c5b14f8d" -->
  <!--@exalt Object id="KSW Fire Ball" type="0xc48d" from="steamworksObjects" sha="dace2000" -->
  <!--@exalt Object id="KSW Large Red Wave" type="0xc493" from="steamworksObjects" sha="bd65742a" -->
  <!--@exalt Object id="KSW Red Arrow" type="0xc49c" from="steamworksObjects" sha="3d2e2f40" -->
  <!--@exalt Object id="KSW Yellow Arrow" type="0xc49b" from="steamworksObjects" sha="46a1578d" -->
  <!--@exalt Object id="King Defend Star Whole" type="0x831d" from="theShattersObjects" sha="b9c216d8" -->
  <!--@exalt Object id="LOD Black Spin" type="0xb204" from="projectiles" sha="d5fd6a7e" -->
  <!--@exalt Object id="LOD Green Ball" type="0xb20d" from="projectiles" sha="4c25b66e" -->
  <!--@exalt Object id="MB Bolt" type="0xbc2b" from="projectiles" sha="9ab0ee07" -->
  <!--@exalt Object id="MB Bubble" type="0xbc2e" from="projectiles" sha="033090b6" -->
  <!--@exalt Object id="MB Maw" type="0xbc2a" from="projectiles" sha="86c4587e" -->
  <!--@exalt Object id="MB Spike" type="0xbc28" from="projectiles" sha="17b9ddbe" -->
  <!--@exalt Object id="MB Spinner" type="0xbc26" from="projectiles" sha="81a46067" -->
  <!--@exalt Object id="MB Swirl" type="0xbc2d" from="projectiles" sha="893f4924" -->
  <!--@exalt Object id="MB Tendril" type="0xbc27" from="projectiles" sha="1f8a3627" -->
  <!--@exalt Object id="MB Vortex" type="0xbc2c" from="projectiles" sha="9985f0af" -->
  <!--@exalt Object id="MB Wave" type="0xbc2f" from="projectiles" sha="2b3a00e5" -->
  <!--@exalt Object id="MB Wiggle" type="0xbc29" from="projectiles" sha="5542690f" -->
  <!--@exalt Object id="MB Wormy" type="0xbc03" from="projectiles" sha="d4a41b00" -->
  <!--@exalt Object id="Midnight Beam" type="0xbb57" from="projectiles" sha="57bc2ab5" -->
  <!--@exalt Object id="Midnight Beam Alt" type="0xbb5d" from="projectiles" sha="e3954e79" -->
  <!--@exalt Object id="Mirror Bow Shot" type="0xbb62" from="projectiles" sha="d15c66a0" -->
  <!--@exalt Object id="Mirror Dagger Shot" type="0xbb61" from="projectiles" sha="e82f5323" -->
  <!--@exalt Object id="Mirror Katana Shot" type="0xbb63" from="projectiles" sha="7607a1dd" -->
  <!--@exalt Object id="Mirror Shard" type="0xbb5a" from="projectiles" sha="f1527cf4" -->
  <!--@exalt Object id="Mirror Staff Shot" type="0xbb5f" from="projectiles" sha="b9c2f2ba" -->
  <!--@exalt Object id="Mirror Sword Shot" type="0xbb60" from="projectiles" sha="945a894f" -->
  <!--@exalt Object id="Mirror Wand Shot" type="0xbb64" from="projectiles" sha="a71e7600" -->
  <!--@exalt Object id="O3 White Big Star FRot" type="0x21ef" from="projectiles" sha="88a20547" -->
  <!--@exalt Object id="O3 White Big Star NRot" type="0xaffe" from="projectiles" sha="9472b528" -->
  <!--@exalt Object id="O3 White Wheel FRot" type="0x2754" from="projectiles" sha="faab5c31" -->
  <!--@exalt Object id="O3 White Wheel SRot" type="0x1e51" from="projectiles" sha="61e9daed" -->
  <!--@exalt Object id="Shade Arrow Red" type="0x8366" from="theShattersObjects" sha="d7a4e02a" -->
  <!--@exalt Object id="Shade Bolt Red" type="0x8368" from="theShattersObjects" sha="6217686f" -->
  <!--@exalt Object id="Slop Energy Blast" type="0xbb7a" from="projectiles" sha="711e7cf3" -->
  <!--@exalt Object id="Slop Energy Bullet" type="0xbb7b" from="projectiles" sha="5df68f0a" -->
  <!--@exalt Object id="Slop Energy Crush" type="0xbb7c" from="projectiles" sha="fe9c2981" -->
  <!--@exalt Object id="Slop Energy Emitter" type="0xbb79" from="projectiles" sha="b60f470d" -->
  <!--@exalt Object id="Slop Energy Shot" type="0xbb74" from="projectiles" sha="d148a2c9" -->
  <!--@exalt Object id="Slop Energy Spear" type="0xbb77" from="projectiles" sha="0d7657e7" -->
  <!--@exalt Object id="Slop Energy Spinner" type="0xbb78" from="projectiles" sha="a9fe2f59" -->
  <!--@exalt Object id="Slop Energy Swirl" type="0xbb75" from="projectiles" sha="11cf6811" -->
  <!--@exalt Object id="Slop Energy Wave" type="0xbb76" from="projectiles" sha="2853d762" -->
  <!--@exalt Object id="Slop Goo Blast" type="0xbb71" from="projectiles" sha="4198f420" -->
  <!--@exalt Object id="Slop Goo Bullet" type="0xbb72" from="projectiles" sha="0d75db3c" -->
  <!--@exalt Object id="Slop Goo Crush" type="0xbb73" from="projectiles" sha="43166e2f" -->
  <!--@exalt Object id="Slop Goo Emitter" type="0xbb70" from="projectiles" sha="aadc3bdf" -->
  <!--@exalt Object id="Slop Goo Shot" type="0xbb6b" from="projectiles" sha="874fe712" -->
  <!--@exalt Object id="Slop Goo Spear" type="0xbb6e" from="projectiles" sha="b6724905" -->
  <!--@exalt Object id="Slop Goo Spinner" type="0xbb6f" from="projectiles" sha="605f67e1" -->
  <!--@exalt Object id="Slop Goo Swirl" type="0xbb6c" from="projectiles" sha="48328893" -->
  <!--@exalt Object id="Slop Goo Wave" type="0xbb6d" from="projectiles" sha="9758fff7" -->
  <!--@exalt Object id="SulfW Cattail Fluff" type="0x6396" from="wetlandsObjects" sha="398fa243" -->
  <!--@exalt Object id="SulfW Thorn Ball Supreme" type="0x65c7" from="wetlandsObjects" sha="722282fb" -->
  <!--@exalt Object id="SulfW Thorn Ring" type="0x65c9" from="wetlandsObjects" sha="c2582ec6" -->
  <!--@exalt Object id="SulfW Thornier Thorn" type="0x63ae" from="wetlandsObjects" sha="4ff4e8cc" -->
  <!--@exalt Object id="SulfW Thorny Spike" type="0x65d2" from="wetlandsObjects" sha="7a639000" -->
  <!--@exalt Object id="Tavern Beer Bolt" type="0xc435" from="rollerRinkObjects" sha="849ed2d2" -->
  <!--@exalt Object id="Tavern Foam Small" type="0xc432" from="rollerRinkObjects" sha="883e3276" -->
  <!--@exalt Object id="Tearing Light" type="0xbb5b" from="projectiles" sha="087f7f9e" -->
  <!--@exalt Object id="Totalia Bolt" type="0xaaac" from="kTesting" sha="e74f62af" -->
  <!--@exalt Object id="Totalia Bullet" type="0xaaaa" from="kTesting" sha="9a4d4631" -->
  <!--@exalt Object id="Totalia Crescent" type="0xaaad" from="kTesting" sha="58e97876" -->
  <!--@exalt Object id="Void Shockwave" type="0xb0a8" from="projectiles" sha="7463dea3" -->
  <!--@exalt Object id="Void Spear" type="0xb0b2" from="projectiles" sha="caf77e7a" -->
  <!--@exalt Object id="White Big Spinner" type="0x6575" from="crystalCaveObjects" sha="d551d19b" -->
  <!--@exalt Object id="steamworks Spinning Wrench" type="0xc0c9" from="steamworksObjects" sha="ea2ad42e" -->
</Objects>
<!-- Last modified by raymond at 7:11 PM EST December 10th, 2026 -->
