<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <Object id="Legion General" type="0x5dc5">
    <Enemy />
    <Class>Character</Class>
    <DisplayId>Legion General</DisplayId>
    <AnimatedTexture>
      <File>Rookie_24x24</File>
      <Index>1</Index>
    </AnimatedTexture>
    <Portrait>
      <AnimatedTexture>
        <File>Rookie_24x24</File>
        <Index>1</Index>
      </AnimatedTexture>
    </Portrait>
    <RandomTexture>
      <AnimatedTexture>
        <File>Rookie_24x24</File>
        <Index>1</Index>
      </AnimatedTexture>
      <AnimatedTexture>
        <File>Rookie_24x24</File>
        <Index>2</Index>
      </AnimatedTexture>
      <AnimatedTexture>
        <File>Rookie_24x24</File>
        <Index>3</Index>
      </AnimatedTexture>
      <AnimatedTexture>
        <File>Rookie_24x24</File>
        <Index>4</Index>
      </AnimatedTexture>
    </RandomTexture>
    <HitSound>monster/minion_of_oryx_hit</HitSound>
    <DeathSound>monster/minion_of_oryx_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>130</Size>
    <ShadowSize>100</ShadowSize>
    <MaxHitPoints>90000</MaxHitPoints>
    <Defense>50</Defense>
    <Exp>25000</Exp>
    <BXP>75000</BXP>
    <RealmScore>2000</RealmScore>
    <TrackLoot />
    <Encounter terrain="Abandoned" aliveMax="1" />
    <Color>0x8F04A8</Color>
    <MinimapIcon piece="Boss" />
    <Hero />
    <Level>20</Level>
    <Quest />
    <HealthBarBoss />
    <God />
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <AlwaysPositiveHealth />
    <KeepDamageRecord />
    <Labels>ENEMY,ENCOUNTER,QUEST,ADEPT_ENCOUNTER</Labels>
    <Projectile id="0">
      <ObjectId>O3 Exalted Big Bolt</ObjectId>
      <Damage>180</Damage>
      <Speed>20</Speed>
      <Size>140</Size>
      <LifetimeMS>3000</LifetimeMS>
      <MultiHit />
      <Acceleration>20</Acceleration>
      <AccelerationDelay>0</AccelerationDelay>
      <SpeedClamp>50</SpeedClamp>
    </Projectile>
    <Projectile id="1">
      <ObjectId>O3 White Big Spinner MRot</ObjectId>
      <Damage>120</Damage>
      <Speed>40</Speed>
      <Size>100</Size>
      <LifetimeMS>3000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="4">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>O3 Exalted Big Wave</ObjectId>
      <Damage>100</Damage>
      <Speed>35</Speed>
      <Size>130</Size>
      <LifetimeMS>3000</LifetimeMS>
      <MultiHit />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="3">
      <ObjectId>O3 White Big Bash</ObjectId>
      <Damage>120</Damage>
      <Speed>50</Speed>
      <Size>110</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="4">Weak</ConditionEffect>
    </Projectile>
    <Projectile id="4">
      <ObjectId>O3 Red Big Spike</ObjectId>
      <Damage>80</Damage>
      <Speed>50</Speed>
      <Size>140</Size>
      <LifetimeMS>3200</LifetimeMS>
      <FaceDir />
      <Boomerang />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="5">
      <ObjectId>O3 Red Big Spike</ObjectId>
      <Damage>80</Damage>
      <Speed>40</Speed>
      <Size>140</Size>
      <LifetimeMS>4000</LifetimeMS>
      <FaceDir />
      <Boomerang />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="6">
      <ObjectId>O3 Red Big Spike</ObjectId>
      <Damage>80</Damage>
      <Speed>30</Speed>
      <Size>140</Size>
      <LifetimeMS>5300</LifetimeMS>
      <FaceDir />
      <Boomerang />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="7">
      <ObjectId>O3 Red Big Spike</ObjectId>
      <Damage>80</Damage>
      <Speed>20</Speed>
      <Size>140</Size>
      <LifetimeMS>8000</LifetimeMS>
      <FaceDir />
      <Boomerang />
      <ArmorPiercing />
    </Projectile>
    <Projectile id="8">
      <ObjectId>LOD White Shot</ObjectId>
      <Damage>120</Damage>
      <Speed>50</Speed>
      <Size>120</Size>
      <LifetimeMS>1600</LifetimeMS>
    </Projectile>
    <Projectile id="9">
      <ObjectId>Ogmur Shield</ObjectId>
      <Damage>150</Damage>
      <Speed>45</Speed>
      <Size>150</Size>
      <LifetimeMS>700</LifetimeMS>
      <ConditionEffect duration="4">Stunned</ConditionEffect>
      <ConditionEffect duration="4">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="10">
      <ObjectId>O3 White Stab</ObjectId>
      <Damage>150</Damage>
      <Speed>55</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="4">Stunned</ConditionEffect>
    </Projectile>
    <Projectile id="11">
      <ObjectId>O3 Exalted Wheel MRot</ObjectId>
      <Damage>160</Damage>
      <Speed>40</Speed>
      <Size>120</Size>
      <LifetimeMS>4000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="4">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="12">
      <ObjectId>Mike's Gilded Arrow</ObjectId>
      <Damage>100</Damage>
      <Speed>60</Speed>
      <Size>120</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="13">
      <ObjectId>Gilded Arrow</ObjectId>
      <Damage>50</Damage>
      <Speed>40</Speed>
      <Size>110</Size>
      <LifetimeMS>5000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
    </Projectile>
    <Projectile id="14">
      <ObjectId>O3 White Glaive</ObjectId>
      <Damage>140</Damage>
      <Speed>40</Speed>
      <Size>110</Size>
      <LifetimeMS>3000</LifetimeMS>
      <Acceleration>-20</Acceleration>
      <AccelerationDelay>0</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <MultiHit />
    </Projectile>
    <Projectile id="15">
      <ObjectId>O3 White Big Bolt</ObjectId>
      <Damage>100</Damage>
      <Speed>70</Speed>
      <Size>160</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="3">Slowed</ConditionEffect>
      <ArmorPiercing />
    </Projectile>
    <Projectile id="16">
      <ObjectId>O3 Exalted Bolt</ObjectId>
      <Damage>130</Damage>
      <Speed>40</Speed>
      <Size>120</Size>
      <LifetimeMS>5000</LifetimeMS>
      <ConditionEffect duration="3">Slowed</ConditionEffect>
      <MultiHit />
    </Projectile>
    <Projectile id="17">
      <ObjectId>O3 White Missile</ObjectId>
      <Damage>100</Damage>
      <Speed>60</Speed>
      <Size>130</Size>
      <LifetimeMS>3000</LifetimeMS>
      <ConditionEffect duration="4">Armor Broken</ConditionEffect>
      <MultiHit />
    </Projectile>
    <Projectile id="18">
      <ObjectId>O3 Black Bolt</ObjectId>
      <Damage>100</Damage>
      <Speed>45</Speed>
      <Size>120</Size>
      <LifetimeMS>3000</LifetimeMS>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="19">
      <ObjectId>O3 Black Bolt</ObjectId>
      <Damage>100</Damage>
      <Speed>55</Speed>
      <Size>120</Size>
      <LifetimeMS>3000</LifetimeMS>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="20">
      <ObjectId>O3 Black Bolt</ObjectId>
      <Damage>100</Damage>
      <Speed>65</Speed>
      <Size>120</Size>
      <LifetimeMS>3000</LifetimeMS>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
    </Projectile>
    <Projectile id="21">
      <ObjectId>O3 White Glaive</ObjectId>
      <Damage>140</Damage>
      <Speed>40</Speed>
      <Size>100</Size>
      <LifetimeMS>3000</LifetimeMS>
      <Acceleration>-40</Acceleration>
      <AccelerationDelay>0</AccelerationDelay>
      <SpeedClamp>0</SpeedClamp>
      <MultiHit />
    </Projectile>
    <Projectile id="22">
      <ObjectId>O3 Exalted Wheel FRot</ObjectId>
      <Damage>150</Damage>
      <Speed>0</Speed>
      <Size>120</Size>
      <LifetimeMS>4000</LifetimeMS>
      <ConditionEffect duration="3">Bleeding</ConditionEffect>
    </Projectile>
    <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">redDust</SoulboundDust>
  </Object>
  <Object id="Legion Footsoldier" type="0x5dc6">
    <DisplayId>Legion Footsoldier</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <RandomTexture>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>30</Index>
      </AnimatedTexture>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>31</Index>
      </AnimatedTexture>
      <AnimatedTexture>
        <File>Rookie_16x16</File>
        <Index>32</Index>
      </AnimatedTexture>
    </RandomTexture>
    <HitSound>monster/minion_of_oryx_hit</HitSound>
    <DeathSound>monster/minion_of_oryx_death</DeathSound>
    <Size>120</Size>
    <MaxHitPoints>6250</MaxHitPoints>
    <Defense>40</Defense>
    <Exp>40</Exp>
    <BXP>200</BXP>
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <SlowImmune />
    <Color>0xCFB53B</Color>
    <Projectile id="0">
      <ObjectId>O3 Claymore</ObjectId>
      <Damage>110</Damage>
      <Speed>50</Speed>
      <Size>110</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>O3 Red Big Wave</ObjectId>
      <Damage>110</Damage>
      <Speed>30</Speed>
      <Size>120</Size>
      <LifetimeMS>1500</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="2">Stunned</ConditionEffect>
      <ConditionEffect duration="2">Slowed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>O3 White Slash</ObjectId>
      <Damage>90</Damage>
      <Speed>60</Speed>
      <Size>110</Size>
      <LifetimeMS>1500</LifetimeMS>
      <ConditionEffect duration="3">Armor Broken</ConditionEffect>
    </Projectile>
    <Projectile id="3">
      <ObjectId>O3 Blue Spear</ObjectId>
      <Damage>120</Damage>
      <Speed>60</Speed>
      <Size>100</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ConditionEffect duration="2">Slowed</ConditionEffect>
    </Projectile>
  </Object>
  <Object id="Legion Major" type="0x5dc7">
    <DisplayId>Legion Major</DisplayId>
    <Enemy />
    <Class>Character</Class>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>32</Index>
    </AnimatedTexture>
    <HitSound>monster/minion_of_oryx_hit</HitSound>
    <DeathSound>monster/minion_of_oryx_death</DeathSound>
    <Size>130</Size>
    <MaxHitPoints>12500</MaxHitPoints>
    <Defense>50</Defense>
    <Exp>40</Exp>
    <BXP>200</BXP>
    <StasisImmune />
    <ParalyzeImmune />
    <PetrifyImmune />
    <SlowImmune />
    <StunImmune />
    <Color>0xFE4B03</Color>
    <Projectile id="0">
      <ObjectId>O3 White Bolt</ObjectId>
      <Damage>120</Damage>
      <Speed>45</Speed>
      <Size>100</Size>
      <LifetimeMS>2000</LifetimeMS>
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
    <Projectile id="1">
      <ObjectId>O3 White Big Star SRot</ObjectId>
      <Damage>150</Damage>
      <Speed>45</Speed>
      <Size>130</Size>
      <LifetimeMS>2500</LifetimeMS>
      <ConditionEffect duration="1">Paralyzed</ConditionEffect>
    </Projectile>
    <Projectile id="2">
      <ObjectId>O3 Red Big Missile</ObjectId>
      <Damage>110</Damage>
      <Speed>30</Speed>
      <Size>120</Size>
      <LifetimeMS>6000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
    </Projectile>
    <Projectile id="3">
      <ObjectId>Gilded Arrow</ObjectId>
      <Damage>90</Damage>
      <Speed>60</Speed>
      <Size>110</Size>
      <LifetimeMS>2000</LifetimeMS>
      <ArmorPiercing />
      <MultiHit />
      <ConditionEffect duration="3">Exposed</ConditionEffect>
    </Projectile>
  </Object>
  <!--@exalt Object id="Legion Spear" type="0x5dba" from="encounters" sha="6f31d7b2" -->
  <!--@exalt Object id="Legion Spear Telegraph" type="0x5dbf" from="encounters" sha="8edae281" -->
  <!--@exalt Object id="Legion Centre Anchor" type="0x5dca" from="encounters" sha="28d748e2" -->
  <Object type="0x55f9" id="New Cube God">
    <Class>Character</Class>
    <DisplayId>Cube God</DisplayId>
    <AnimatedTexture>
      <File>Rookie_16x16</File>
      <Index>10</Index>
    </AnimatedTexture>
    <HitSound>monster/cubes_hit</HitSound>
    <DeathSound>monster/cubes_death</DeathSound>
    <CustomHitbox x="0" y="0" scale="2.0" />
    <Size>120</Size>
    <MaxHitPoints>45000</MaxHitPoints>
    <Exp>25000</Exp>
    <BXP>75000</BXP>
    <Hero />
    <RealmScore>2000</RealmScore>
    <Quest />
    <HealthBarBoss />
    <God />
    <KeepDamageRecord />
    <Encounter terrain="SpriteForest,EternalFrost" aliveMax="1" />
    <Color>0x8F04A8</Color>
    <MinimapIcon piece="Boss" />
    <TrackLoot />
    <StasisImmune />
    <PetrifyImmune />
    <Level>20</Level>
    <Cube />
    <Projectile id="0">
      <ObjectId>Dark Blue Magic</ObjectId>
      <Speed>100</Speed>
      <Damage>100</Damage>
      <LifetimeMS>2400</LifetimeMS>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Blue Bolt</ObjectId>
      <Speed>80</Speed>
      <Damage>150</Damage>
      <LifetimeMS>2500</LifetimeMS>
    </Projectile>
    <Defense>40</Defense>
    <Enemy />
    <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">greenDust</SoulboundDust>
    <KillStat stat="CubeKills" />
    <KillStat stat="EncounterKills" />
    <KillStat stat="GodKills" />
    <DamageBasedXP />
    <Labels>ENCOUNTER,Cube God,ADEPT_ENCOUNTER</Labels>
  </Object>
  <Object type="0x55fa" id="New Cube Overseer">
    <Class>Character</Class>
    <Enemy />
    <DisplayId>Cube Overseer</DisplayId>
    <AnimatedTexture>
      <File>Rookie_8x8</File>
      <Index>54</Index>
    </AnimatedTexture>
    <HitSound>monster/cubes_hit</HitSound>
    <DeathSound>monster/cubes_death</DeathSound>
    <MaxHitPoints>1500</MaxHitPoints>
    <Cube />
    <Projectile id="0">
      <ObjectId>Orange Magic</ObjectId>
      <Speed>100</Speed>
      <Damage>60</Damage>
      <LifetimeMS>2400</LifetimeMS>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Fire Bolt</ObjectId>
      <Speed>80</Speed>
      <Damage>100</Damage>
      <LifetimeMS>2500</LifetimeMS>
    </Projectile>
    <Size>130</Size>
    <Exp>15</Exp>
    <BXP>71</BXP>
    <KillStat stat="CubeKills" />
  </Object>
  <Object type="0x55fb" id="New Cube Defender">
    <Group>New Cube Minions</Group>
    <Class>Character</Class>
    <Enemy />
    <DisplayId>Cube Defender</DisplayId>
    <AnimatedTexture>
      <File>Rookie_8x8</File>
      <Index>51</Index>
    </AnimatedTexture>
    <HitSound>monster/cubes_hit</HitSound>
    <DeathSound>monster/cubes_death</DeathSound>
    <MaxHitPoints>1000</MaxHitPoints>
    <Cube />
    <Projectile id="0">
      <ObjectId>Yellow Magic</ObjectId>
      <Speed>100</Speed>
      <Damage>50</Damage>
      <LifetimeMS>2400</LifetimeMS>
      <Wavy />
    </Projectile>
    <Size>100</Size>
    <Exp>10</Exp>
    <BXP>47</BXP>
    <KillStat stat="CubeKills" />
  </Object>
  <Object type="0x55fc" id="New Cube Blaster">
    <Group>New Cube Minions</Group>
    <Class>Character</Class>
    <Enemy />
    <DisplayId>Cube Blaster</DisplayId>
    <AnimatedTexture>
      <File>Rookie_8x8</File>
      <Index>52</Index>
    </AnimatedTexture>
    <HitSound>monster/cubes_hit</HitSound>
    <DeathSound>monster/cubes_death</DeathSound>
    <MaxHitPoints>500</MaxHitPoints>
    <Cube />
    <Projectile id="0">
      <ObjectId>Green Star</ObjectId>
      <Speed>60</Speed>
      <Damage>10</Damage>
      <ConditionEffect duration="3">Slowed</ConditionEffect>
      <LifetimeMS>2700</LifetimeMS>
    </Projectile>
    <Projectile id="1">
      <ObjectId>Cyan Magic</ObjectId>
      <Speed>100</Speed>
      <Damage>40</Damage>
      <LifetimeMS>2400</LifetimeMS>
    </Projectile>
    <Size>80</Size>
    <Exp>5</Exp>
    <BXP>23</BXP>
    <KillStat stat="CubeKills" />
  </Object>
  <!--@exalt Object id="Maze Minotaur" type="0x8705" from="encounters" sha="b786d864" -->
  <!--@exalt Object id="Maze Minotaur Pillar Object" type="0x8706" from="encounters" sha="77c32e39" -->
  <!--@exalt Object id="Maze Minotaur Wall Object" type="0x8709" from="encounters" sha="3cfd1f5e" -->
  <!--@exalt Object id="Maze Minotaur Anchor" type="0x8707" from="encounters" sha="e32368a0" -->
  <!--@exalt Object id="Maze Minotaur Wall Break" type="0x8708" from="encounters" sha="92a7bcd7" -->
  <!--@exalt Object id="Tower Obstacle Small" type="0xbb26" from="encounters" sha="30740d4c" -->
  <!--@exalt Object id="Tower Obstacle Large" type="0xbb27" from="encounters" sha="a6bd0446" -->
  <!--@exalt Object id="Towering Perfection" type="0xbb25" from="encounters" sha="24edba47" -->
  <!--@exalt Object id="Tower Pattern" type="0xbb33" from="encounters" sha="0a80cbbd" -->
  <!--@exalt Object id="Tower Red Cube" type="0xaf5e" from="encounters" sha="e57f829c" -->
  <!--@exalt Object id="Tower Yellow Cube" type="0xaf5f" from="encounters" sha="f61006ac" -->
  <!--@exalt Object id="Tower Green Cube" type="0xbb2a" from="encounters" sha="d2979543" -->
  <!--@exalt Object id="Tower Blue Cube" type="0xbb2b" from="encounters" sha="6db4b881" -->
  <!--@exalt Object id="Tower Bottom" type="0xbb2c" from="encounters" sha="4fc8e666" -->
  <!--@exalt Object id="Tower Top" type="0xbb2d" from="encounters" sha="9faee05f" -->
  <!--@exalt Object id="The Plague Doctor" type="0x86b9" from="encounters" sha="4d23b2d6" -->
  <!--@exalt Object id="The Plague Doctor Cure A" type="0x86ba" from="encounters" sha="92ffc40b" -->
  <!--@exalt Object id="The Plague Doctor Cure A Effect" type="0x86c8" from="encounters" sha="31eebd88" -->
  <!--@exalt Object id="The Plague Doctor Cure B" type="0x86bb" from="encounters" sha="ba1b0db8" -->
  <!--@exalt Object id="The Plague Doctor Cure B Effect" type="0x86c9" from="encounters" sha="9b71cbf9" -->
  <!--@exalt Object id="The Plague Doctor Cure C" type="0x86bc" from="encounters" sha="71487644" -->
  <!--@exalt Object id="The Plague Doctor Cure C Effect" type="0x86ca" from="encounters" sha="57fe006e" -->
  <!--@exalt Object id="The Plague Doctor Leech" type="0x86c7" from="encounters" sha="3f444e39" -->
  <!--@exalt Object id="Sigma Werewolf" type="0x86ce" from="encounters" sha="520bbb08" -->
  <!--@exalt Object id="Sigma Werewolf Shoot Helper A" type="0x86cf" from="encounters" sha="5bcae084" -->
  <!--@exalt Object id="Sigma Werewolf Shoot Helper B" type="0x86d0" from="encounters" sha="0ddff9b6" -->
  <!--@exalt Object id="Sigma Werewolf Target" type="0x86d1" from="encounters" sha="c988d057" -->
  <!--@exalt Object id="Sigma Werewolf Anchor" type="0x86d2" from="encounters" sha="3a108a17" -->
  <!--@exalt Object id="Daughter of Limon" type="0x872d" from="encounters" sha="6ee27bce" -->
  <!--@exalt Object id="Daughter of Limon Controller" type="0xc7ba" from="encounters" sha="67e9cbf9" -->
  <!--@exalt Object id="Daughter of Limon Laser" type="0x57a1" from="encounters" sha="c0249340" -->
  <!--@exalt Object id="Daughter of Limon Star" type="0x57a2" from="encounters" sha="581c43f5" -->
  <!--@exalt Object id="Daughter of Limon Portal" type="0xC756" from="encounters" sha="c34c3418" -->
  <!--@exalt Object id="Bloodroot Heart" type="0x8715" from="encounters" sha="873d5106" -->
  <!--@exalt Object id="Bloodroot Heart Red Blood Cell" type="0x8716" from="encounters" sha="1bff27ce" -->
  <!--@exalt Object id="Bloodroot Heart White Blood Cell" type="0x8717" from="encounters" sha="d18a29ad" -->
  <!--@exalt Object id="Bloodroot Heart Target" type="0x8714" from="encounters" sha="4aa0fabe" -->
  <!--@exalt Object id="Adult Baneserpent" type="0x8698" from="encounters" sha="fce0edc2" -->
  <!--@exalt Object id="Baneserpent Head 1" type="0x8699" from="encounters" sha="7f570585" -->
  <!--@exalt Object id="Baneserpent Head 2" type="0x869a" from="encounters" sha="a2b56a9c" -->
  <!--@exalt Object id="Baneserpent Head 3" type="0x869b" from="encounters" sha="e7e8dc5d" -->
  <!--@exalt Object id="Baneserpent Neck 1" type="0x86a3" from="encounters" sha="1972dada" -->
  <!--@exalt Object id="Baneserpent Neck 2" type="0x86a4" from="encounters" sha="ed5a9a28" -->
  <!--@exalt Object id="Baneserpent Neck 3" type="0x86a5" from="encounters" sha="0cf1479b" -->
  <!--@exalt Object id="Baneserpent Head Anchor 1" type="0x86a6" from="encounters" sha="aaed81fa" -->
  <!--@exalt Object id="Baneserpent Head Anchor 2" type="0x86a7" from="encounters" sha="8e2bd738" -->
  <!--@exalt Object id="Baneserpent Head Anchor 3" type="0x86a8" from="encounters" sha="8c284b10" -->
  <!--@exalt Object id="Baneserpent Impact" type="0x86a9" from="encounters" sha="aef4e28f" -->
  <!--@exalt Object id="Baneserpent Impact Telegraph" type="0x86aa" from="encounters" sha="89c7c741" -->
  <!--@exalt Object id="Baneserpent Controller" type="0x86ab" from="encounters" sha="e00d536a" -->
  <!--@exalt Object id="Cube Deity" type="0xbb37" from="encounters" sha="d5dffba4" -->
  <!--@exalt Object id="Deity Overseer" type="0xbb38" from="encounters" sha="2bf96e5d" -->
  <!--@exalt Object id="Deity Defender" type="0xbb39" from="encounters" sha="39a021fe" -->
  <!--@exalt Object id="Deity Blaster" type="0xbb40" from="encounters" sha="e7b6adcc" -->
  <!--@exalt Object id="Skull Knight" type="0x86e9" from="encounters" sha="503420a3" -->
  <!--@exalt Object id="Skull Knight Target" type="0x86f1" from="encounters" sha="27b918cb" -->
  <!--@exalt Object id="New Train Point 1" type="0x561c" from="encounters" sha="fcd9f3ea" -->
  <!--@exalt Object id="New Train Point 2" type="0x564b" from="encounters" sha="832691c5" -->
  <!--@exalt Object id="New Train Point 3" type="0x564c" from="encounters" sha="f57c6411" -->
  <!--@exalt Object id="New Train Point 4" type="0x564D" from="encounters" sha="6b2fd8ef" -->
  <!--@exalt Object id="New Train Point 5" type="0x564E" from="encounters" sha="116c29bb" -->
  <!--@exalt Object id="New Train Point 6" type="0x564F" from="encounters" sha="1376446f" -->
  <!--@exalt Object id="New Train Point 7" type="0x5650" from="encounters" sha="a459d793" -->
  <!--@exalt Object id="New Train Point 8" type="0x5651" from="encounters" sha="f25e8e76" -->
  <!--@exalt Object id="New Train Point 9" type="0x5652" from="encounters" sha="7c77516d" -->
  <!--@exalt Object id="New Train Point 10" type="0x5653" from="encounters" sha="061f8226" -->
  <!--@exalt Object id="New Train Helper" type="0x5654" from="encounters" sha="592a1b52" -->
  <!--@exalt Object id="New Train Helper 2" type="0x5655" from="encounters" sha="0c20c00c" -->
  <!--@exalt Object id="New Train Invulnerability Helper" type="0x5656" from="encounters" sha="cacde77b" -->
  <!--@exalt Object id="New Train Transition Helper" type="0x5657" from="encounters" sha="5b617d83" -->
  <!--@exalt Object id="New Train Invulnerability Teleporter" type="0x5659" from="encounters" sha="87a0d57f" -->
  <!--@exalt Object id="New Segment Invulnerability Chooser" type="0x565A" from="encounters" sha="89e682d0" -->
  <!--@exalt Object id="New Train Smoke" type="0x565B" from="encounters" sha="25e90577" -->
  <!--@exalt Object id="New Train Encounter Spawner" type="0x565C" from="encounters" sha="2daf6489" -->
  <!--@exalt Object id="New Train Encounter" type="0x565D" from="encounters" sha="4f8eb720" -->
  <!--@exalt Object id="New Train Encounter Body" type="0x565E" from="encounters" sha="9775432c" -->
  <!--@exalt Object id="New Train Encounter Tail" type="0x565F" from="encounters" sha="1a1000d5" -->
  <!--@exalt Object id="New Train Shot" type="0x5660" from="encounters" sha="8b89dbf6" -->
  <!--@exalt Object id="New Train Shot Curved" type="0x5661" from="encounters" sha="5ad31020" -->
  <!--@exalt Object id="New Train Encounter Bullet Split" type="0x5662" from="encounters" sha="74db09e9" -->
  <!--@exalt Object id="New Train Encounter Bullet Split 2" type="0x5663" from="encounters" sha="57efbf02" -->
  <!--@exalt Object id="New KSW Tinkerer 1" type="0x5664" from="encounters" sha="5d6782cb" -->
  <!--@exalt Object id="New KSW Tinkerer Turret 1" type="0x5665" from="encounters" sha="7e56f994" -->
  <!--@exalt Object id="New KSW Tinkerer 2" type="0x5666" from="encounters" sha="a16f0e4d" -->
  <!--@exalt Object id="New KSW Tinkerer Turret 2" type="0x5667" from="encounters" sha="f605765f" -->
  <!--@exalt Object id="New KSW Tinkerer 3" type="0x5668" from="encounters" sha="1038f5ea" -->
  <!--@exalt Object id="New KSW Tinkerer Turret 3" type="0x5669" from="encounters" sha="4a98e992" -->
  <!--@exalt Object id="New KSW Tinkerer 4" type="0x566A" from="encounters" sha="3426bf6f" -->
  <!--@exalt Object id="New KSW Tinkerer Turret 4" type="0x566B" from="encounters" sha="333f8c86" -->
  <!--@exalt Object id="New Train Cart 1" type="0x566C" from="encounters" sha="acb6b9db" -->
  <!--@exalt Object id="New Train Cart 2" type="0x566D" from="encounters" sha="9e3f5c51" -->
  <!--@exalt Object id="New Train Cart Invisible" type="0x566E" from="encounters" sha="6846b324" -->
  <!--@exalt Object id="Balaam Red Shot" type="0xb0f8" from="projectiles" sha="0a289f90" -->
  <!--@exalt Object id="Basilisk Claw" type="0x368d" from="secludedThicketObjects" sha="a9677399" -->
  <!--@exalt Object id="Blaster Shot" type="0xbb49" from="projectiles" sha="20d61b79" -->
  <!--@exalt Object id="Blaster Spinner" type="0xbb4a" from="projectiles" sha="4ef0db47" -->
  <!--@exalt Object id="Colossal Blast" type="0xb0cf" from="projectiles" sha="7d723d4b" -->
  <!--@exalt Object id="Corruption Star" type="0xabab" from="cursedLibraryObjects" sha="930737a0" -->
  <!--@exalt Object id="Cultist Gaius Shot" type="0xb0f3" from="projectiles" sha="11db5c1d" -->
  <!--@exalt Object id="Defender Shot" type="0xbb48" from="projectiles" sha="dbb7b97a" -->
  <!--@exalt Object id="Deity Big Square" type="0xbb99" from="projectiles" sha="67a31eb0" -->
  <!--@exalt Object id="Deity Diamond 1" type="0xbb3f" from="projectiles" sha="3fdffcbf" -->
  <!--@exalt Object id="Deity Diamond 2" type="0xbb42" from="projectiles" sha="51dd4d02" -->
  <!--@exalt Object id="Deity Purple Bolt" type="0xbb9a" from="projectiles" sha="6d8d4394" -->
  <!--@exalt Object id="Deity Spinner 1" type="0xbb3d" from="projectiles" sha="f10ad109" -->
  <!--@exalt Object id="Deity Spinner 2" type="0xbb3e" from="projectiles" sha="f894410e" -->
  <!--@exalt Object id="Deity Spray 1" type="0xbb43" from="projectiles" sha="d226516a" -->
  <!--@exalt Object id="Deity Spray 2" type="0xbb44" from="projectiles" sha="a98ad77b" -->
  <!--@exalt Object id="Deity Spray 3" type="0xbb45" from="projectiles" sha="e20300f6" -->
  <!--@exalt Object id="Deity Spray 4" type="0xbb46" from="projectiles" sha="e4639522" -->
  <!--@exalt Object id="Demonic Wave" type="0x3693" from="secludedThicketObjects" sha="3389650e" -->
  <!--@exalt Object id="Directed Flame" type="0x821d" from="theShattersObjects" sha="55af2e36" -->
  <!--@exalt Object id="GC Blue Worm Shot" type="0x1598" from="fungalCavernObjects" sha="8b347ec5" -->
  <!--@exalt Object id="Great Basilisk Bolt" type="0x3681" from="secludedThicketObjects" sha="18a5cfec" -->
  <!--@exalt Object id="Guard Spear Small" type="0x8214" from="theShattersObjects" sha="bf31dac9" -->
  <!--@exalt Object id="Guard Wave Huge" type="0x8215" from="theShattersObjects" sha="897d589b" -->
  <!--@exalt Object id="Guard Wave Large" type="0x8210" from="theShattersObjects" sha="d8b37495" -->
  <!--@exalt Object id="Guard Wave Medium" type="0x820f" from="theShattersObjects" sha="b75e73f2" -->
  <!--@exalt Object id="InvisibleLaser" type="0x375e" from="projectiles" sha="abdcb571" -->
  <!--@exalt Object id="King Huge Shuriken Void" type="0x836c" from="theShattersObjects" sha="2feac4d2" -->
  <!--@exalt Object id="LOD Blue Blast" type="0xb209" from="projectiles" sha="e561ad59" -->
  <!--@exalt Object id="LOD Blue Bullet" type="0xb20a" from="projectiles" sha="adecf406" -->
  <!--@exalt Object id="LOD Blue Fireball" type="0xb208" from="projectiles" sha="9ddc756b" -->
  <!--@exalt Object id="LOD Blue Storm" type="0xb20b" from="projectiles" sha="ee8da04f" -->
  <!--@exalt Object id="MV Bubble" type="0x501a" from="moonlightVillageObjects" sha="38015a33" -->
  <!--@exalt Object id="MV Ice Shard" type="0x5014" from="moonlightVillageObjects" sha="3a9e51ab" -->
  <!--@exalt Object id="MV Water Twirl" type="0x5019" from="moonlightVillageObjects" sha="a870be48" -->
  <!--@exalt Object id="Molek Shockwave" type="0xb0f5" from="projectiles" sha="c5143d07" -->
  <!--@exalt Object id="O3 Exalted Wheel FRot" type="0xb455" from="projectiles" sha="33381b42" -->
  <!--@exalt Object id="O3 Red Spinner NRot" type="0x4b97" from="projectiles" sha="d24f1df0" -->
  <!--@exalt Object id="O3 White Big Star SRot" type="0x8dd" from="projectiles" sha="e297af1c" -->
  <!--@exalt Object id="SulfW Telegraph Arrow" type="0x65c8" from="wetlandsObjects" sha="c88ee570" -->
  <!--@exalt Object id="Tower Blue 1" type="0xbb2f" from="projectiles" sha="28688816" -->
  <!--@exalt Object id="Tower Blue 2" type="0xbb30" from="projectiles" sha="9108f280" -->
  <!--@exalt Object id="Tower Green 1" type="0xbb2e" from="projectiles" sha="98871ca9" -->
  <!--@exalt Object id="Tower Red 1" type="0xbb29" from="projectiles" sha="243c588d" -->
  <!--@exalt Object id="Tower Yellow 1" type="0xbb31" from="projectiles" sha="6e3a9563" -->
  <!--@exalt Object id="Tower Yellow 2" type="0xbb32" from="projectiles" sha="8858f209" -->
  <!--@exalt Object id="Train Big Animated Bolt Projectile" type="0x7281" from="projectiles" sha="bf9b6453" -->
  <!--@exalt Object id="Train Big Animated Lightning Projectile" type="0x7289" from="projectiles" sha="9e588f10" -->
  <!--@exalt Object id="Train Big Bolt Projectile" type="0x7184" from="projectiles" sha="1e0c3433" -->
  <!--@exalt Object id="Train Big Red Projectile" type="0x7180" from="projectiles" sha="3cd15ff9" -->
  <!--@exalt Object id="Train Big Smoke Projectile" type="0x7189" from="projectiles" sha="c9072780" -->
  <!--@exalt Object id="Train Big Yellow Projectile" type="0x7181" from="projectiles" sha="52f0e241" -->
  <!--@exalt Object id="Train Gear Projectile" type="0x7187" from="projectiles" sha="87d9d90f" -->
  <!--@exalt Object id="Train Purple Projectile" type="0x7377" from="projectiles" sha="7f4dd697" -->
  <!--@exalt Object id="Train Red Projectile" type="0x7378" from="projectiles" sha="063ddcfe" -->
  <!--@exalt Object id="Train Red Smoke Projectile" type="0x7397" from="projectiles" sha="9d038069" -->
  <!--@exalt Object id="Train Small Red Projectile" type="0x7183" from="projectiles" sha="61731398" -->
  <!--@exalt Object id="Train Small Smoke Projectile" type="0x7190" from="projectiles" sha="151a3e37" -->
  <!--@exalt Object id="Train Small Yellow Projectile" type="0x7182" from="projectiles" sha="c6e9a019" -->
  <!--@exalt Object id="Train Smoke Bullet Split Projectile" type="0x7374" from="projectiles" sha="2d0e9163" -->
  <!--@exalt Object id="Villager Gold Sword" type="0x81eb" from="theShattersObjects" sha="3ee5d468" -->
  <!--@exalt Object id="steamworks Fire Shield" type="0xc0e2" from="steamworksObjects" sha="e99d72a4" -->
</Objects>
<!-- Last modified by raymond at 7:52 PM EST December 23rd, 2026 -->
