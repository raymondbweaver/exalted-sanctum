<?xml version="1.0" encoding="utf-8"?>
<Objects>
  <!--@exalt Object id="Realm Encounter Location" type="0xc47a" from="encounters" sha="b92029ff" -->
  <!--@exalt Object id="Realm Setpiece Location" type="0xc47b" from="encounters" sha="b264d466" -->
  <!--@exalt Object id="Realm 1 Master" type="0xc101" from="encounters" sha="2da05692" -->
  <Object type="0x55c7" id="New shtrs Defense System">
      <DisplayId>Avatar of the Forgotten King</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <Quest />
      <HealthBarBoss />
      <Level>20</Level>
      <God />
      <StasisImmune />
      <StunImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <DazedImmune />
      <Hero />
      <KeepDamageRecord />
      <Encounter terrain="SanguineForest" aliveMax="1" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <RealmScore>3000</RealmScore>
      <PerRealmMax>1</PerRealmMax>
      <HitSound>monster/golems_hit</HitSound>
      <DeathSound>monster/beholder_death</DeathSound>
      <MaxHitPoints>125000</MaxHitPoints>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>200</Size>
      <Defense>90</Defense>
      <Exp>60000</Exp>
      <BXP>180000</BXP>
      <TrackLoot />
      <AnimatedTexture>
        <File>theShattersChars32x32</File>
        <Index>7</Index>
      </AnimatedTexture>
      <AltTexture id="1">
        <AnimatedTexture>
          <File>theShattersChars32x32</File>
          <Index>8</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="2">
        <AnimatedTexture>
          <File>theShattersChars32x32</File>
          <Index>9</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="3">
        <AnimatedTexture>
          <File>theShattersChars32x32</File>
          <Index>10</Index>
        </AnimatedTexture>
      </AltTexture>
      <Animation prob="1" period="0" id="Destroy">
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x120</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x121</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x122</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x123</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x124</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x125</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x126</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x127</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x128</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x129</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x12a</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x12b</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x12c</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x12d</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x12e</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x12f</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x130</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x131</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x132</Index>
          </Texture>
        </Frame>
        <Frame time="51">
          <Texture>
            <File>theShattersObjects32x32</File>
            <Index>0x133</Index>
          </Texture>
        </Frame>
      </Animation>
      <Projectile id="0">
        <ObjectId>Fire Spin</ObjectId>
        <Damage>150</Damage>
        <Speed>30</Speed>
        <LifetimeMS>4000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ConditionEffect duration="4">Armor Broken</ConditionEffect>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Fire Blaster</ObjectId>
        <Speed>30</Speed>
        <Damage>170</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="2">
        <ObjectId>Avatar Flame Wave</ObjectId>
        <Speed>25</Speed>
        <Damage>170</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>30</Acceleration>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>200</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="3">
        <ObjectId>Fire Tip</ObjectId>
        <Speed>25</Speed>
        <Damage>130</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>30</Acceleration>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="4">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>40</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="5">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>50</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="6">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>60</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="7">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>70</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="8">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>80</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="9">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>90</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="10">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>100</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="11">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>110</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="12">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>120</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="13">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>130</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="14">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>140</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="15">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>150</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="16">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>30</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="17">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>20</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="18">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>10</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>-500</Acceleration>
        <SpeedClamp>0</SpeedClamp>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="19">
        <ObjectId>Fire Ball Spinner</ObjectId>
        <Size>150</Size>
        <Speed>0</Speed>
        <Damage>190</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <Wavy />
      </Projectile>
      <Projectile id="20">
        <ObjectId>Fire Spin</ObjectId>
        <Size>100</Size>
        <Speed>60</Speed>
        <Damage>200</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <TurnRate>20</TurnRate>
      </Projectile>
      <Projectile id="21">
        <ObjectId>Fire Spin</ObjectId>
        <Size>100</Size>
        <Speed>40</Speed>
        <Damage>200</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
        <CircleTurnAngle>90</CircleTurnAngle>
        <CircleTurnDelay>2000</CircleTurnDelay>
      </Projectile>
      <Projectile id="22">
        <ObjectId>Fire Spin</ObjectId>
        <Size>100</Size>
        <Speed>40</Speed>
        <Damage>200</Damage>
        <LifetimeMS>6000</LifetimeMS>
        <MultiHit />
        <CircleTurnAngle>90</CircleTurnAngle>
        <CircleTurnDelay>1500</CircleTurnDelay>
      </Projectile>
      <Projectile id="23">
        <ObjectId>Avatar Death Fire Spinner</ObjectId>
        <Speed>30</Speed>
        <Damage>170</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="24">
        <ObjectId>Avatar Death Blast 1</ObjectId>
        <Speed>25</Speed>
        <Damage>170</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>30</Acceleration>
        <MultiHit />
        <ConditionEffect duration="4">Unstable</ConditionEffect>
      </Projectile>
      <Projectile id="25">
        <ObjectId>Avatar Death Blast 2</ObjectId>
        <Speed>25</Speed>
        <Damage>130</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>30</Acceleration>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="26">
        <ObjectId>Avatar Fire Spin</ObjectId>
        <Size>100</Size>
        <Speed>40</Speed>
        <Damage>200</Damage>
        <LifetimeMS>6000</LifetimeMS>
        <MultiHit />
        <CircleTurnAngle>90</CircleTurnAngle>
        <CircleTurnDelay>1500</CircleTurnDelay>
      </Projectile>
      <Projectile id="27">
        <ObjectId>Avatar Fire Spin</ObjectId>
        <Speed>30</Speed>
        <Damage>170</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="28">
        <ObjectId>Avatar Death Blast 1</ObjectId>
        <Speed>130</Speed>
        <Damage>0</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>200</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="29">
        <ObjectId>Avatar Death Blast 1</ObjectId>
        <Speed>130</Speed>
        <Damage>0</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>175</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="30">
        <ObjectId>Avatar Death Blast 1</ObjectId>
        <Speed>130</Speed>
        <Damage>0</Damage>
        <LifetimeMS>4000</LifetimeMS>
        <ConditionEffect duration="4">Unstable</ConditionEffect>
        <Size>150</Size>
        <MultiHit />
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">purpleDust</SoulboundDust>
      <KillStat stat="UndeadKills" />
      <KillStat stat="EncounterKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENCOUNTER,shtrs Defense System,VETERAN_ENCOUNTER</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAnimDestroy">
          <StyleStep id="Destroy" loop="1">SetAnimation</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="New Encounter Bomb" type="0x55c8" from="encounters" sha="cc809603" -->
  <!--@exalt Object id="New shtrs Safe Ground" type="0x55c9" from="encounters" sha="3cbb7b8a" -->
  <!--@exalt Object id="New Shatters Portal Spirit" type="0x55ca" from="encounters" sha="1eded501" -->
  <!--@exalt Object id="New shtrs shadowmans" type="0x55cb" from="encounters" sha="554993b1" -->
  <!--@exalt Object id="New ShadowBombs" type="0x55cc" from="encounters" sha="5f940928" -->
  <!--@exalt Object id="New ShadowBombs Deflated" type="0x55cd" from="encounters" sha="a57ce6c7" -->
  <!--@exalt Object id="New Blobomb Grave" type="0x55ce" from="encounters" sha="72605d20" -->
  <!--@exalt Object id="New shtrs Pillar 1" type="0x55cf" from="encounters" sha="afe07907" -->
  <!--@exalt Object id="New shtrs Pillar 2" type="0x55d0" from="encounters" sha="ccb33642" -->
  <!--@exalt Object id="New shtrs Pillar 3" type="0x55d1" from="encounters" sha="e7e66913" -->
  <!--@exalt Object id="New shtrs Pillar 4" type="0x55d2" from="encounters" sha="60828d10" -->
  <!--@exalt Object id="New shtrs Pillar 1a" type="0x55d3" from="encounters" sha="077714ee" -->
  <!--@exalt Object id="New shtrs Pillar 2a" type="0x55d4" from="encounters" sha="393a573c" -->
  <!--@exalt Object id="New shtrs Pillar 3a" type="0x55d5" from="encounters" sha="6e78279a" -->
  <!--@exalt Object id="New shtrs Pillar 4a" type="0x55d6" from="encounters" sha="b538624c" -->
  <!--@exalt Object id="New shtrs blobomb maker" type="0x55d7" from="encounters" sha="690cc3a3" -->
  <!--@exalt Object id="New shtrs eyeswarmer" type="0x55d8" from="encounters" sha="1c03a5ff" -->
  <!--@exalt Object id="New LOD Rock Dragon Marker BR" type="0x55d9" from="encounters" sha="2832ffd7" -->
  <!--@exalt Object id="New LOD Rock Dragon Marker BL" type="0x55da" from="encounters" sha="3509254b" -->
  <!--@exalt Object id="New LOD Rock Dragon Marker TR" type="0x55db" from="encounters" sha="2012f785" -->
  <!--@exalt Object id="New LOD Rock Dragon Marker TL" type="0x55dc" from="encounters" sha="9c89a968" -->
  <!--@exalt Object id="New LOD Rock Dragon Marker C" type="0x55dd" from="encounters" sha="8eb5bad4" -->
  <!--@exalt Object id="New LOD Rock Dragon Movement" type="0x55de" from="encounters" sha="cf0bb802" -->
  <Object type="0x55df" id="New LOD Rock Dragon Head">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Rock Dragon</DisplayId>
      <Portrait>
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x78</Index>
        </Texture>
      </Portrait>
      <AnimatedTexture>
        <File>lairOfDraconisChars16x16</File>
        <Index>9</Index>
      </AnimatedTexture>
      <HitSound>monster/bats_hit</HitSound>
      <DeathSound>monster/bats_death</DeathSound>
      <MaxHitPoints>36000</MaxHitPoints>
      <Defense>50</Defense>
      <Exp>25000</Exp>
      <BXP>75000</BXP>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>140</Size>
      <RealmScore>2000</RealmScore>
      <Flying />
      <Z>0.34</Z>
      <DontFaceAttacks />
      <StasisImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <SlowImmune />
      <KeepDamageRecord />
      <Hero />
      <Encounter terrain="Abandoned,EternalFrost" aliveMax="1" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <PerRealmMax>1</PerRealmMax>
      <Quest />
      <God />
      <Level>20</Level>
      <TrackLoot />
      <AltTexture id="1">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x78</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x79</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="3">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x7a</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="4">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x7b</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="5">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x7c</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="6">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x7d</Index>
        </Texture>
      </AltTexture>
      <Projectile id="0">
        <ObjectId>Fire Bust Shot</ObjectId>
        <Damage>120</Damage>
        <Speed>120</Speed>
        <Size>120</Size>
        <LifetimeMS>800</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Fire Bust Shot</ObjectId>
        <Damage>120</Damage>
        <Speed>70</Speed>
        <Size>120</Size>
        <LifetimeMS>800</LifetimeMS>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Dragon Eye Laser</ObjectId>
        <Damage>140</Damage>
        <Speed>140</Speed>
        <Size>280</Size>
        <LifetimeMS>1200</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="3">
        <ObjectId>Dragon Eye Blast</ObjectId>
        <Damage>160</Damage>
        <Speed>45</Speed>
        <Size>180</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ParticleTrail />
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">redDust</SoulboundDust>
      <HealthBarBoss radius="30" />
      <KillStat stat="BeastKills" />
      <KillStat stat="EncounterKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENEMY,MINIBOSS,BOSSFIGHT,QUEST,STASISIMMUNE,TRACKLOOT,BEAST,GOD,ENCOUNTER,New LOD Rock Dragon Head,ADEPT_ENCOUNTER</Labels>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt4">
          <StyleStep altTextureId="4">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt5">
          <StyleStep altTextureId="5">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt6">
          <StyleStep altTextureId="6">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="New LOD Rock Dragon Leader 1" type="0x55e0" from="encounters" sha="da3e45ac" -->
  <!--@exalt Object id="New LOD Rock Dragon Leader 2" type="0x55e1" from="encounters" sha="4f754da3" -->
  <!--@exalt Object id="New LOD Rock Dragon Cleanup" type="0x55e2" from="encounters" sha="a7b893ca" -->
  <Object type="0x55e3" id="New LOD Rock Dragon Body">
      <Enemy />
      <Class>Character</Class>
      <Group>New LOD Rock Dragon Body Segments</Group>
      <DisplayId>Rock Dragon</DisplayId>
      <Texture>
        <File>lairOfDraconisObjects16x16</File>
        <Index>0x75</Index>
      </Texture>
      <Animation prob="1" period="1.2">
        <Frame time="0.4">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x74</Index>
          </Texture>
        </Frame>
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x75</Index>
          </Texture>
        </Frame>
        <Frame time="0.4">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x76</Index>
          </Texture>
        </Frame>
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x74</Index>
          </Texture>
        </Frame>
      </Animation>
      <HitSound>monster/bats_hit</HitSound>
      <DeathSound>monster/bats_death</DeathSound>
      <MaxHitPoints>5000</MaxHitPoints>
      <Defense>10</Defense>
      <Exp>0</Exp>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>120</Size>
      <Flying />
      <Z>0.35</Z>
      <DontFaceAttacks />
      <StasisImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <SlowImmune />
      <Projectile id="0">
        <ObjectId>Invisible</ObjectId>
        <Damage>100</Damage>
        <Speed>0</Speed>
        <Size>180</Size>
        <LifetimeMS>100</LifetimeMS>
      </Projectile>
      <KillStat stat="BeastKills" />
      <Labels>ENEMY,STASISIMMUNE,BEAST</Labels>
    </Object>
  <Object type="0x55e4" id="New LOD Rock Dragon Body Eye">
      <Enemy />
      <Class>Character</Class>
      <Group>New LOD Rock Dragon Body Segments</Group>
      <DisplayId>Rock Dragon</DisplayId>
      <Texture>
        <File>lairOfDraconisObjects16x16</File>
        <Index>0x6a</Index>
      </Texture>
      <AltTexture id="1">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x72</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x73</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="3">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x71</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="4">
        <Texture>
          <File>lairOfDraconisObjects16x16</File>
          <Index>0x70</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="5">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0xb0</Index>
        </Texture>
      </AltTexture>
      <HitSound>monster/bats_hit</HitSound>
      <DeathSound>monster/bats_death</DeathSound>
      <MaxHitPoints>8000</MaxHitPoints>
      <Defense>10</Defense>
      <Exp>0</Exp>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>120</Size>
      <Flying />
      <Z>0.35</Z>
      <DontFaceAttacks />
      <StasisImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <SlowImmune />
      <Projectile id="0">
        <ObjectId>Invisible</ObjectId>
        <Damage>100</Damage>
        <Speed>0</Speed>
        <Size>180</Size>
        <LifetimeMS>100</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Dragon Eye Blast</ObjectId>
        <Damage>120</Damage>
        <Speed>65</Speed>
        <Size>180</Size>
        <LifetimeMS>2000</LifetimeMS>
      </Projectile>
      <KillStat stat="BeastKills" />
      <Labels>ENEMY,STASISIMMUNE,BEAST</Labels>
      <Presentation>
        <Style id="SetAlt5">
          <StyleStep altTextureId="5">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt4">
          <StyleStep altTextureId="4">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x55e5" id="New LOD Rock Dragon Bomb">
      <Enemy />
      <DisplayId>Rock Dragon</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>lairOfDraconisObjects16x16</File>
        <Index>0x77</Index>
      </Texture>
      <Exp>0</Exp>
      <Size>120</Size>
      <Animation prob="1.0" period="0.4">
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x75</Index>
          </Texture>
        </Frame>
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x77</Index>
          </Texture>
        </Frame>
      </Animation>
      <Projectile id="0">
        <ObjectId>Body Bomb Blast</ObjectId>
        <Damage>150</Damage>
        <Speed>100</Speed>
        <Size>160</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <Invincible />
      <Labels>ENEMY</Labels>
    </Object>
  <Object type="0x55e6" id="New LOD Rock Dragon Bomb Eye">
      <Enemy />
      <DisplayId>Rock Dragon</DisplayId>
      <Class>Character</Class>
      <Texture>
        <File>lairOfDraconisObjects16x16</File>
        <Index>0x6f</Index>
      </Texture>
      <Exp>0</Exp>
      <Size>120</Size>
      <Animation prob="1.0" period="0.4">
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x71</Index>
          </Texture>
        </Frame>
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x6f</Index>
          </Texture>
        </Frame>
      </Animation>
      <Projectile id="0">
        <ObjectId>Dragon Eye Laser</ObjectId>
        <Damage>150</Damage>
        <Speed>100</Speed>
        <Size>280</Size>
        <LifetimeMS>1200</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Invincible />
      <Labels>ENEMY</Labels>
    </Object>
  <Object type="0x55e7" id="New LOD Rock Dragon Tail">
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>lairOfDraconisChars16x16</File>
        <Index>10</Index>
      </AnimatedTexture>
      <HitSound>monster/bats_hit</HitSound>
      <DeathSound>monster/bats_death</DeathSound>
      <Invincible />
      <Exp>0</Exp>
      <Size>120</Size>
      <Flying />
      <Z>0.35</Z>
      <Labels>ENEMY</Labels>
    </Object>
  <Object type="0x55e8" id="New LOD Rock Dragon Bat">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Rock Dragon Bat</DisplayId>
      <Texture>
        <File>lairOfDraconisObjects16x16</File>
        <Index>0x7e</Index>
      </Texture>
      <HitSound>monster/bats_hit</HitSound>
      <DeathSound>monster/bats_death</DeathSound>
      <MaxHitPoints>3000</MaxHitPoints>
      <Defense>10</Defense>
      <Exp>0</Exp>
      <Size>100</Size>
      <Z>0.2</Z>
      <Flying />
      <ShadowSize>80</ShadowSize>
      <Animation prob="1.0" period="0.4">
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x7e</Index>
          </Texture>
        </Frame>
        <Frame time="0.2">
          <Texture>
            <File>lairOfDraconisObjects16x16</File>
            <Index>0x7f</Index>
          </Texture>
        </Frame>
      </Animation>
      <Projectile id="0">
        <ObjectId>Sonic Bat Boom Rock</ObjectId>
        <Damage>80</Damage>
        <Speed>80</Speed>
        <Size>200</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Sonic Bat Boom Rock</ObjectId>
        <Damage>60</Damage>
        <Speed>70</Speed>
        <Size>160</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Sonic Bat Boom Rock</ObjectId>
        <Damage>40</Damage>
        <Speed>60</Speed>
        <Size>120</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <Projectile id="3">
        <ObjectId>Sonic Bat Spinner Rock</ObjectId>
        <Damage>80</Damage>
        <Speed>50</Speed>
        <Size>100</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ConditionEffect duration="1.6">Slowed</ConditionEffect>
      </Projectile>
      <KillStat stat="CritterKills" />
      <Labels>ENEMY,MINION,CRITTER,MINION_MID</Labels>
      <SpecialSpawn category="Heroic_Orb_Mid">Heroic Orb</SpecialSpawn>
      <SpecialSpawn category="Defense_Orb">Orb of Defense</SpecialSpawn>
      <SpecialSpawn category="Frenzy_Orb">Orb of Frenzy</SpecialSpawn>
      <SpecialSpawn category="Damage_Orb">Orb of Damage</SpecialSpawn>
      <SpecialSpawn category="Range_Orb">Orb of Range</SpecialSpawn>
      <SpecialSpawn category="Speed_Orb">Orb of Speed</SpecialSpawn>
      <SpecialSpawn category="Swarm_Spider_Mid_Spawner">Swarm Spider Mid Spawner</SpecialSpawn>
      <SpecialSpawn category="Swarm_Spirit_Snake_Spawner">Swarm Spirit Snake Spawner</SpecialSpawn>
    </Object>
  <Object type="0x55ec" id="New Lord of the Lost Lands">
      <DisplayId>Lord of the Lost Lands</DisplayId>
      <Level>20</Level>
      <Enemy />
      <Class>Character</Class>
      <Hero />
      <RealmScore>2000</RealmScore>
      <Quest />
      <HealthBarBoss />
      <God />
      <KeepDamageRecord />
      <Encounter aliveMax="1" terrain="RunicTundra" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <ParalyzeImmune />
      <StasisImmune />
      <StunImmune />
      <SlowImmune />
      <DazedImmune />
      <PetrifyImmune />
      <TrackLoot />
      <AnimatedTexture>
        <File>sorcEncountersChars16x16</File>
        <Index>67</Index>
      </AnimatedTexture>
      <AltTexture id="1">
        <Texture>
          <File>sorcEncountersObjects16x16</File>
          <Index>446</Index>
        </Texture>
      </AltTexture>
      <Animation id="Swirl" period="0" prob="1">
        <Frame time="0.1">
          <Texture>
            <File>sorcEncountersObjects16x16</File>
            <Index>443</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>sorcEncountersObjects16x16</File>
            <Index>444</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>sorcEncountersObjects16x16</File>
            <Index>445</Index>
          </Texture>
        </Frame>
      </Animation>
      <Animation id="Protection" period="0" prob="1">
        <Frame time="0.15">
          <Texture>
            <File>sorcEncountersObjects32x32</File>
            <Index>74</Index>
          </Texture>
        </Frame>
        <Frame time="0.15">
          <Texture>
            <File>sorcEncountersObjects32x32</File>
            <Index>75</Index>
          </Texture>
        </Frame>
        <Frame time="0.15">
          <Texture>
            <File>sorcEncountersObjects32x32</File>
            <Index>76</Index>
          </Texture>
        </Frame>
        <Frame time="0.15">
          <Texture>
            <File>sorcEncountersObjects32x32</File>
            <Index>77</Index>
          </Texture>
        </Frame>
        <Frame time="0.15">
          <Texture>
            <File>sorcEncountersObjects32x32</File>
            <Index>78</Index>
          </Texture>
        </Frame>
        <Frame time="0.15">
          <Texture>
            <File>sorcEncountersObjects32x32</File>
            <Index>79</Index>
          </Texture>
        </Frame>
      </Animation>
      <HitSound>monster/golems_hit</HitSound>
      <DeathSound>monster/beholder_death</DeathSound>
      <MaxHitPoints>100000</MaxHitPoints>
      <AlwaysPositiveHealth />
      <Projectile id="1">
        <ObjectId>LotL Vortex</ObjectId>
        <Speed>50</Speed>
        <Damage>250</Damage>
        <Size>300</Size>
        <CollisionMult>2.0</CollisionMult>
        <LifetimeMS>4000</LifetimeMS>
        <TurnRate>360</TurnRate>
        <TurnAcceleration>-0.3</TurnAcceleration>
        <TurnClamp>180</TurnClamp>
        <MultiHit />
        <PassesCover />
        <ConditionEffect duration="5">Bleeding</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>LotL Vortex</ObjectId>
        <Speed>50</Speed>
        <Damage>250</Damage>
        <Size>300</Size>
        <CollisionMult>2.0</CollisionMult>
        <LifetimeMS>4000</LifetimeMS>
        <TurnRate>-360</TurnRate>
        <TurnAcceleration>0.3</TurnAcceleration>
        <TurnClamp>-180</TurnClamp>
        <MultiHit />
        <PassesCover />
        <ConditionEffect duration="5">Bleeding</ConditionEffect>
      </Projectile>
      <Projectile id="3">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>30</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <TurnRate>67.5</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="4">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>60</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <TurnRate>67.5</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="5">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>90</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <TurnRate>67.5</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="6">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>30</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <TurnRate>-67.5</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="7">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>60</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <TurnRate>-67.5</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="8">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>90</Speed>
        <Damage>90</Damage>
        <Size>120</Size>
        <LifetimeMS>2000</LifetimeMS>
        <TurnRate>-67.5</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="9">
        <ObjectId>LotL Energy Swirl</ObjectId>
        <Speed>50</Speed>
        <Damage>80</Damage>
        <Size>120</Size>
        <LifetimeMS>3000</LifetimeMS>
        <TurnRate>180</TurnRate>
        <MultiHit />
        <PassesCover />
        <TurnAcceleration>-0.2</TurnAcceleration>
      </Projectile>
      <Projectile id="10">
        <ObjectId>LotL Energy Swirl</ObjectId>
        <Speed>50</Speed>
        <Damage>80</Damage>
        <Size>120</Size>
        <LifetimeMS>3000</LifetimeMS>
        <TurnRate>-180</TurnRate>
        <MultiHit />
        <PassesCover />
        <TurnAcceleration>0.2</TurnAcceleration>
      </Projectile>
      <Projectile id="11">
        <ObjectId>LotL Explosion</ObjectId>
        <Speed>60</Speed>
        <Damage>90</Damage>
        <ArmorPiercing />
        <Size>150</Size>
        <CollisionMult>1.2</CollisionMult>
        <LifetimeMS>3000</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="12">
        <ObjectId>LotL Explosion</ObjectId>
        <Speed>30</Speed>
        <SpeedClamp>150</SpeedClamp>
        <AccelerationDelay>500</AccelerationDelay>
        <Acceleration>100</Acceleration>
        <Damage>90</Damage>
        <ArmorPiercing />
        <Size>150</Size>
        <CollisionMult>1.2</CollisionMult>
        <LifetimeMS>3000</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="13">
        <ObjectId>LotL Flat Earth Ice Wall</ObjectId>
        <Speed>100</Speed>
        <SpeedClamp>20</SpeedClamp>
        <Acceleration>-100</Acceleration>
        <Damage>120</Damage>
        <Size>125</Size>
        <CollisionMult>0.75</CollisionMult>
        <LifetimeMS>5000</LifetimeMS>
        <MultiHit />
        <PassesCover />
        <ProtectFromSink />
      </Projectile>
      <Projectile id="14">
        <ObjectId>LotL Energy Blast</ObjectId>
        <Speed>100</Speed>
        <Damage>110</Damage>
        <Size>150</Size>
        <CollisionMult>1.5</CollisionMult>
        <LifetimeMS>1500</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="15">
        <ObjectId>LotL Rage Blast</ObjectId>
        <Speed>20</Speed>
        <SpeedClamp>100</SpeedClamp>
        <AccelerationDelay>1000</AccelerationDelay>
        <Acceleration>100</Acceleration>
        <Damage>130</Damage>
        <Size>120</Size>
        <LifetimeMS>3000</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="16">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>100</Speed>
        <Damage>50</Damage>
        <CurrentHealthDamage>0.02</CurrentHealthDamage>
        <Size>120</Size>
        <LifetimeMS>1500</LifetimeMS>
        <TurnRate>30</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="17">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>0</Speed>
        <SpeedClamp>100</SpeedClamp>
        <Acceleration>1000000</Acceleration>
        <AccelerationDelay>100</AccelerationDelay>
        <Damage>50</Damage>
        <CurrentHealthDamage>0.02</CurrentHealthDamage>
        <Size>120</Size>
        <LifetimeMS>1500</LifetimeMS>
        <TurnRate>30</TurnRate>
        <TurnRateDelay>100</TurnRateDelay>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="18">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>100</Speed>
        <Damage>50</Damage>
        <CurrentHealthDamage>0.02</CurrentHealthDamage>
        <Size>120</Size>
        <LifetimeMS>1500</LifetimeMS>
        <TurnRate>-30</TurnRate>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="19">
        <ObjectId>LotL Ice Shard</ObjectId>
        <Speed>0</Speed>
        <SpeedClamp>100</SpeedClamp>
        <Acceleration>1000000</Acceleration>
        <AccelerationDelay>100</AccelerationDelay>
        <Damage>50</Damage>
        <CurrentHealthDamage>0.02</CurrentHealthDamage>
        <Size>120</Size>
        <LifetimeMS>1500</LifetimeMS>
        <TurnRate>-30</TurnRate>
        <TurnRateDelay>100</TurnRateDelay>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="20">
        <ObjectId>SulfW Telegraph Arrow</ObjectId>
        <Speed>100</Speed>
        <Damage>0</Damage>
        <Size>200</Size>
        <LifetimeMS>1500</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="21">
        <ObjectId>LotL Ice Blast</ObjectId>
        <Speed>60</Speed>
        <Damage>125</Damage>
        <Size>150</Size>
        <CollisionMult>1.2</CollisionMult>
        <LifetimeMS>2500</LifetimeMS>
        <MultiHit />
        <PassesCover />
        <ConditionEffect duration="0.8">Slowed</ConditionEffect>
      </Projectile>
      <CustomHitbox scale="2.0" x="0" y="0" />
      <Size>120</Size>
      <Defense>30</Defense>
      <Exp>35000</Exp>
      <BXP>175000</BXP>
      <Block absolutelyNoPlayerWithin="10.5" />
      <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="7" seasonalBonus="0.15">purpleDust</SoulboundDust>
      <KillStat stat="HumanoidKills" />
      <KillStat stat="EncounterKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENCOUNTER,VETERAN_ENCOUNTER</Labels>
      <Presentation>
        <Style id="Death">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="Swirl">
          <StyleStep id="Swirl">SetAnimation</StyleStep>
        </Style>
        <Style id="Protection">
          <StyleStep id="Protection">SetAnimation</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x55f0" id="New Grand Sphinx">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Grand Sphinx</DisplayId>
      <AnimatedTexture>
        <File>Rookie_24x24</File>
        <Index>10</Index>
      </AnimatedTexture>
      <HitSound>monster/ghost_god_hit</HitSound>
      <DeathSound>monster/ghost_god_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>160</Size>
      <MaxHitPoints>65000</MaxHitPoints>
      <Defense>25</Defense>
      <God />
      <StasisImmune />
      <Hero />
      <Quest />
      <KeepDamageRecord />
      <HealthBarBoss />
      <Encounter terrain="Abandoned,EternalFrost" aliveMax="1" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <TrackLoot />
      <Level>20</Level>
      <Exp>25000</Exp>
      <BXP>75000</BXP>
      <RealmScore>2000</RealmScore>
      <PerRealmMax>2</PerRealmMax>
      <Projectile id="0">
        <ObjectId>Fireball</ObjectId>
        <Speed>80</Speed>
        <Damage>85</Damage>
        <Size>110</Size>
        <LifetimeMS>1350</LifetimeMS>
        <ConditionEffect duration="4">Weak</ConditionEffect>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Zedshot</ObjectId>
        <Speed>55</Speed>
        <Damage>150</Damage>
        <Size>130</Size>
        <LifetimeMS>1900</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <Projectile id="2">
        <ObjectId>Hellfire</ObjectId>
        <Speed>67</Speed>
        <Damage>120</Damage>
        <Size>125</Size>
        <LifetimeMS>1600</LifetimeMS>
        <MultiHit />
        <PassesCover />
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">redDust</SoulboundDust>
      <KillStat stat="BeastKills" />
      <KillStat stat="EncounterKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENCOUNTER,Grand Sphinx,ADEPT_ENCOUNTER</Labels>
    </Object>
  <!--@exalt Object id="New Tomb Wall Deleter" type="0x55f1" from="encounters" sha="f470b8ec" -->
  <Object type="0x55f2" id="New Horrid Reaper">
      <DisplayId>Horrid Reaper</DisplayId>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>charsRookie8x8</File>
        <Index>74</Index>
      </AnimatedTexture>
      <HitSound>monster/trees_hit</HitSound>
      <DeathSound>monster/trees_death</DeathSound>
      <Size>100</Size>
      <MaxHitPoints>6000</MaxHitPoints>
      <Defense>15</Defense>
      <Exp>0</Exp>
      <Projectile id="0">
        <ObjectId>Black Missile</ObjectId>
        <Speed>70</Speed>
        <Damage>80</Damage>
        <Size>110</Size>
        <LifetimeMS>1550</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Fire Missile</ObjectId>
        <Speed>90</Speed>
        <Damage>65</Damage>
        <Size>80</Size>
        <LifetimeMS>1400</LifetimeMS>
        <MultiHit />
      </Projectile>
      <KillStat stat="GrotesqueKills" />
    </Object>
  <Object type="0x55f3" id="New Skull Shrine">
      <Class>Character</Class>
      <DisplayId>Skull Shrine</DisplayId>
      <AnimatedTexture>
        <File>risenHellChars16x16</File>
        <Index>6</Index>
      </AnimatedTexture>
      <HitSound>monster/skull_shrine_hit</HitSound>
      <DeathSound>monster/skull_shrine_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>120</Size>
      <MaxHitPoints>45000</MaxHitPoints>
      <Exp>25000</Exp>
      <BXP>75000</BXP>
      <Defense>40</Defense>
      <Enemy />
      <KeepDamageRecord />
      <Hero />
      <RealmScore>2000</RealmScore>
      <Quest />
      <HealthBarBoss />
      <God />
      <Encounter aliveMax="1" terrain="RisenHell,EternalFrost" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <TrackLoot />
      <StasisImmune />
      <PetrifyImmune />
      <Level>20</Level>
      <Projectile>
        <ObjectId>Purple Magic</ObjectId>
        <Speed>100</Speed>
        <Damage>100</Damage>
        <LifetimeMS>2400</LifetimeMS>
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">greenDust</SoulboundDust>
      <KillStat stat="UndeadKills" />
      <KillStat stat="EncounterKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENCOUNTER,Skull Shrine,ADEPT_ENCOUNTER</Labels>
    </Object>
  <Object type="0x55f4" id="New Red Flaming Skull">
      <Group>New Flaming Skulls</Group>
      <Class>Character</Class>
      <Enemy />
      <DisplayId>Red Flaming Skull</DisplayId>
      <AnimatedTexture>
        <File>risenHellChars8x8</File>
        <Index>0</Index>
      </AnimatedTexture>
      <HitSound>monster/flaming_skulls_hit</HitSound>
      <DeathSound>monster/flaming_skulls_death</DeathSound>
      <MaxHitPoints>1000</MaxHitPoints>
      <Size>120</Size>
      <Flying />
      <Z>0.2</Z>
      <Exp>10</Exp>
      <BXP>47</BXP>
      <Projectile>
        <ObjectId>Red Fire</ObjectId>
        <Speed>100</Speed>
        <Damage>80</Damage>
        <LifetimeMS>2400</LifetimeMS>
      </Projectile>
      <KillStat stat="UndeadKills" />
    </Object>
  <Object type="0x55f5" id="New Blue Flaming Skull">
      <Group>New Flaming Skulls</Group>
      <Class>Character</Class>
      <Enemy />
      <DisplayId>Blue Flaming Skull</DisplayId>
      <AnimatedTexture>
        <File>risenHellChars8x8</File>
        <Index>1</Index>
      </AnimatedTexture>
      <HitSound>monster/flaming_skulls_hit</HitSound>
      <DeathSound>monster/flaming_skulls_death</DeathSound>
      <MaxHitPoints>750</MaxHitPoints>
      <Size>120</Size>
      <Flying />
      <Z>0.2</Z>
      <Exp>7</Exp>
      <BXP>33</BXP>
      <Projectile>
        <ObjectId>Blue Magic</ObjectId>
        <Speed>100</Speed>
        <Damage>60</Damage>
        <LifetimeMS>2400</LifetimeMS>
      </Projectile>
      <KillStat stat="UndeadKills" />
    </Object>
  <!--@exalt Object id="New Pumpkin Shrine" type="0x55f6" from="encounters" sha="1a431495" -->
  <!--@exalt Object id="New Green Floating Pumpkin" type="0x55f7" from="encounters" sha="0704450d" -->
  <!--@exalt Object id="New Blue Floating Pumpkin" type="0x55f8" from="encounters" sha="d81c01cd" -->
  <!--@exalt Object id="New Turkey God" type="0x55fd" from="encounters" sha="90574521" -->
  <!--@exalt Object id="New Turkey God Overseer" type="0x55fe" from="encounters" sha="51710fa9" -->
  <!--@exalt Object id="New Turkey God Defender" type="0x55ff" from="encounters" sha="415babd3" -->
  <!--@exalt Object id="New Turkey God Blaster" type="0x5600" from="encounters" sha="83f7d72a" -->
  <Object type="0x5601" id="New Pentaract Eye">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Pentaract Eye</DisplayId>
      <AnimatedTexture>
        <File>Rookie_8x8</File>
        <Index>53</Index>
      </AnimatedTexture>
      <MaxHitPoints>650</MaxHitPoints>
      <Size>80</Size>
      <Exp>40</Exp>
      <BXP>200</BXP>
      <Projectile id="0">
        <ObjectId>White Bolt</ObjectId>
        <Speed>150</Speed>
        <Damage>80</Damage>
        <LifetimeMS>500</LifetimeMS>
        <MultiHit />
      </Projectile>
      <KillStat stat="GrotesqueKills" />
    </Object>
  <Object type="0x5602" id="New Pentaract Tower">
      <Enemy />
      <Class>Character</Class>
      <TrackLoot />
      <DisplayId>Pentaract Tower</DisplayId>
      <Texture>
        <File>risenHellObjects16x16</File>
        <Index>150</Index>
      </Texture>
      <Animation prob="1" period="0.4">
        <Frame time="0.1">
          <Texture>
            <File>risenHellObjects16x16</File>
            <Index>150</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>risenHellObjects16x16</File>
            <Index>151</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>risenHellObjects16x16</File>
            <Index>152</Index>
          </Texture>
        </Frame>
        <Frame time="0.1">
          <Texture>
            <File>risenHellObjects16x16</File>
            <Index>153</Index>
          </Texture>
        </Frame>
      </Animation>
      <Projectile id="0">
        <ObjectId>Silver Shield</ObjectId>
        <Damage>150</Damage>
        <Speed>60</Speed>
        <LifetimeMS>600</LifetimeMS>
        <ConditionEffect duration="2">Stunned</ConditionEffect>
        <Size>160</Size>
      </Projectile>
      <MaxHitPoints>15000</MaxHitPoints>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>120</Size>
      <Exp>40</Exp>
      <BXP>200</BXP>
      <God />
      <StasisImmune />
      <KeepDamageRecord />
      <HealthBarBoss radius="30" />
      <KillStat stat="StructureKills" />
      <DamageBasedXP />
    </Object>
  <Object type="0x5603" id="New Pentaract">
      <Enemy />
      <DisplayId>Pentaract</DisplayId>
      <Texture>
        <File>exaltLofiChar8x8</File>
        <Index>0xb5</Index>
      </Texture>
      <Class>Character</Class>
      <Size>0</Size>
      <Hero />
      <RealmScore>2000</RealmScore>
      <Quest />
      <God />
      <Encounter terrain="DeadChurch,EternalFrost" aliveMax="1" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <Level>20</Level>
      <Exp>25000</Exp>
      <BXP>75000</BXP>
      <Invincible />
      <KillStat stat="EncounterKills" />
      <Labels>ENCOUNTER,ADEPT_ENCOUNTER</Labels>
    </Object>
  <!--@exalt Object id="New Pentaract Tower Corpse" type="0x5604" from="encounters" sha="6d2ee4d9" -->
  <!--@exalt Object id="New Pentaract Tower Ultra" type="0x5605" from="encounters" sha="8032540b" -->
  <!--@exalt Object id="New Hermit WaterDrain" type="0x5606" from="encounters" sha="65c9710e" -->
  <Object type="0x5607" id="New Hermit God">
      <DisplayId>Hermit God</DisplayId>
        NORMAL angry, shadow rising, invis, angry
        <AnimatedTexture><File>charsVeteran16x16</File><Index>9</Index></AnimatedTexture><Portrait><AnimatedTexture><File>charsVeteran16x16</File><Index>9</Index></AnimatedTexture></Portrait><AltTexture id="1"><AnimatedTexture><File>exaltChars16x16dEncounters2</File><Index>12</Index></AnimatedTexture></AltTexture><AltTexture id="2"><AnimatedTexture><File>charsVeteran16x16</File><Index>10</Index></AnimatedTexture></AltTexture><AltTexture id="3"><Texture><File>invisible</File><Index>0</Index></Texture></AltTexture><AltTexture id="4"><AnimatedTexture><File>charsVeteran16x16</File><Index>9</Index></AnimatedTexture></AltTexture>
        --&gt;
        <Group>New Hermit God Encounter</Group><Enemy /><Class>Character</Class><Hero /><RealmScore>2000</RealmScore><Quest /><HealthBarBoss /><God /><Encounter terrain="CoralReefs,EternalFrost" aliveMax="1" /><Color>0x8F04A8</Color><MinimapIcon piece="Boss" /><TrackLoot /><StasisImmune /><Level>20</Level><PerRealmMax>2</PerRealmMax><KeepDamageRecord /><HitSound>monster/skeletons_hit</HitSound><DeathSound>monster/dwarves_death</DeathSound><MaxHitPoints>55000</MaxHitPoints><Exp>25000</Exp><BXP>75000</BXP><CustomHitbox x="0" y="0" scale="2.0" /><Size>140</Size><Defense>35</Defense><Projectile id="0"><ObjectId>InkBubbles</ObjectId><Speed>55</Speed><Damage>45</Damage><Size>90</Size><LifetimeMS>3000</LifetimeMS></Projectile><Projectile id="1"><ObjectId>OctoBlast</ObjectId><Speed>55</Speed><Damage>65</Damage><Size>110</Size><LifetimeMS>3000</LifetimeMS></Projectile><Projectile id="2"><ObjectId>Deep Sea Blast</ObjectId><Speed>55</Speed><Damage>100</Damage><Size>210</Size><LifetimeMS>3200</LifetimeMS><MultiHit /></Projectile><Projectile id="3"><ObjectId>Deep Sea Blast Yellow</ObjectId><Speed>55</Speed><Damage>100</Damage><Size>210</Size><LifetimeMS>3200</LifetimeMS><MultiHit /></Projectile><KillStat stat="BeastKills" /><KillStat stat="EncounterKills" /><KillStat stat="GodKills" /><DamageBasedXP /><Presentation><Style id="SetAlt4"><StyleStep altTextureId="4">SetAltTexture</StyleStep></Style><Style id="SetAlt2"><StyleStep altTextureId="2">SetAltTexture</StyleStep></Style><Style id="SetAlt1"><StyleStep altTextureId="1">SetAltTexture</StyleStep></Style></Presentation><Labels>Hermit God,ADEPT_ENCOUNTER</Labels></Object>
  <Object type="0x5608" id="New Hermit Minion">
      <DisplayId>Hermit Minion</DisplayId>
      <AnimatedTexture>
        <File>exaltChars8x8rEncounters</File>
        <Index>21</Index>
      </AnimatedTexture>
      <Class>Character</Class>
      <Group>New Hermit God Encounter</Group>
      <Enemy />
      <Size>100</Size>
      <ShadowSize>90</ShadowSize>
      <MaxHitPoints>2200</MaxHitPoints>
      <Defense>0</Defense>
      <Exp>1</Exp>
      <BXP>4</BXP>
      <HitSound>monster/wooden_walls_hit</HitSound>
      <DeathSound>monster/stone_walls_death</DeathSound>
      <Projectile id="0">
        <ObjectId>Snake Shot Yellow</ObjectId>
        <Damage>50</Damage>
        <Speed>65</Speed>
        <Size>80</Size>
        <LifetimeMS>1500</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Yellow Swipe</ObjectId>
        <Damage>60</Damage>
        <Speed>45</Speed>
        <Size>100</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ConditionEffect duration=".4">Paralyzed</ConditionEffect>
      </Projectile>
      <KillStat stat="CritterKills" />
    </Object>
  <!--@exalt Object id="New Whirlpool" type="0x5609" from="encounters" sha="bb07f7fd" -->
  <Object type="0x560a" id="New Hermit God Tentacle">
      <DisplayId>Hermit God Tentacle</DisplayId>
      <AnimatedTexture>
        <File>charsVeteran16x16</File>
        <Index>11</Index>
      </AnimatedTexture>
      <AltTexture id="1">
        <AnimatedTexture>
          <File>charsVeteran16x16</File>
          <Index>11</Index>
        </AnimatedTexture>
      </AltTexture>
      <Group>New Hermit God Encounter</Group>
      <Enemy />
      <Class>Character</Class>
      <ShadowSize>100</ShadowSize>
      <TrackLoot />
      <HitSound>monster/dwarves_death</HitSound>
      <DeathSound>monster/flayers_hit</DeathSound>
      <MaxHitPoints>7500</MaxHitPoints>
      <Exp>0</Exp>
      <Size>110</Size>
      <Defense>15</Defense>
      <Projectile id="0">
        <ObjectId>Tentacle Wall</ObjectId>
        <Speed>35</Speed>
        <Damage>45</Damage>
        <Size>100</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Tentacle Ball</ObjectId>
        <Speed>40</Speed>
        <Damage>40</Damage>
        <Size>80</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <KillStat stat="BeastKills" />
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="New Hermit God Tentacle Spawner" type="0x560b" from="encounters" sha="8a9188a6" -->
  <!--@exalt Object id="New Hermit God Drop" type="0x560c" from="encounters" sha="726cc659" -->
  <!--@exalt Object id="New Zombie Horde" type="0x560d" from="encounters" sha="17e9aaf6" -->
  <!--@exalt Object id="New Bonegrind 2" type="0x560e" from="encounters" sha="555a152f" -->
  <!--@exalt Object id="New Horde Spawner" type="0x560f" from="encounters" sha="4a6b5f84" -->
  <!--@exalt Object id="New Beach Bum" type="0x5612" from="encounters" sha="83b4c401" -->
  <Object type="0x5613" id="New Water Mine">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Water Mine</DisplayId>
      <AnimatedTexture>
        <File>charsVeteran16x16</File>
        <Index>8</Index>
      </AnimatedTexture>
      <HitSound>monster/traps_hit</HitSound>
      <DeathSound>monster/traps_death</DeathSound>
      <Size>100</Size>
      <ShadowSize>100</ShadowSize>
      <MaxHitPoints>1000</MaxHitPoints>
      <Defense>30</Defense>
      <Exp>40</Exp>
      <BXP>200</BXP>
      <Projectile id="0">
        <ObjectId>LavaBombBlast</ObjectId>
        <Damage>80</Damage>
        <Speed>60</Speed>
        <Size>120</Size>
        <LifetimeMS>450</LifetimeMS>
      </Projectile>
      <KillStat stat="StructureKills" />
    </Object>
  <!--@exalt Object id="New Water Mine Path" type="0x5614" from="encounters" sha="5ce4d4de" -->
  <Object type="0x5615" id="New Beach Spectre">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Beach Spectre</DisplayId>
      <AnimatedTexture>
        <File>charsRookie8x8</File>
        <Index>73</Index>
      </AnimatedTexture>
      <HitSound>monster/dragons_hit</HitSound>
      <DeathSound>monster/dragons_death</DeathSound>
      <Size>100</Size>
      <ShadowSize>100</ShadowSize>
      <MaxHitPoints>800</MaxHitPoints>
      <Defense>5</Defense>
      <NoMiniMap />
      <Flying />
      <Z>0.2</Z>
      <Exp>20</Exp>
      <BXP>200</BXP>
      <Projectile>
        <ObjectId>Ghostly Arrow</ObjectId>
        <Speed>66</Speed>
        <Damage>35</Damage>
        <Size>50</Size>
        <LifetimeMS>800</LifetimeMS>
      </Projectile>
      <KillStat stat="UndeadKills" />
    </Object>
  <!--@exalt Object id="New Beach Spectre Spawner" type="0x5616" from="encounters" sha="a47efdc4" -->
  <Object type="0x5617" id="New Tempest Cloud">
      <Enemy />
      <Class>Character</Class>
      <Texture>
        <File>invisible</File>
        <Index>0</Index>
      </Texture>
      <DisplayId>Tempest Cloud</DisplayId>
      <AltTexture id="1">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x33</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="2">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x33</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="3">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x34</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="4">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x35</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="5">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x36</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="6">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x37</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="7">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x38</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="8">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x39</Index>
        </Texture>
      </AltTexture>
      <AltTexture id="9">
        <Texture>
          <File>exaltLofiObjBig</File>
          <Index>0x3a</Index>
        </Texture>
      </AltTexture>
      <Invincible />
      <HitSound>monster/sprites_hit</HitSound>
      <DeathSound>monster/sprites_death</DeathSound>
      <Size>0</Size>
      <Flying />
      <Z>0.8</Z>
      <Projectile id="0">
        <ObjectId>Lightning Bolt</ObjectId>
        <Damage>66</Damage>
        <Speed>40</Speed>
        <Size>80</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt4">
          <StyleStep altTextureId="4">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt5">
          <StyleStep altTextureId="5">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt6">
          <StyleStep altTextureId="6">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt7">
          <StyleStep altTextureId="7">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt8">
          <StyleStep altTextureId="8">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt9">
          <StyleStep altTextureId="9">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x5618" id="New Vengeful Spirit">
      <Class>Character</Class>
      <DisplayId>Vengeful Spirit</DisplayId>
      <AnimatedTexture>
        <File>charsVeteran16x16</File>
        <Index>12</Index>
      </AnimatedTexture>
      <HitSound>monster/flaming_skulls_hit</HitSound>
      <DeathSound>monster/beholder_death</DeathSound>
      <MaxHitPoints>2000</MaxHitPoints>
      <Exp>0</Exp>
      <Enemy />
      <Size>0</Size>
      <ShadowSize>80</ShadowSize>
      <Z>0.3</Z>
      <Flying />
      <Projectile>
        <ObjectId>Ghostly Blast</ObjectId>
        <Speed>85</Speed>
        <Damage>65</Damage>
        <Size>100</Size>
        <LifetimeMS>600</LifetimeMS>
      </Projectile>
      <KillStat stat="UndeadKills" />
    </Object>
  <!--@exalt Object id="New Ghost Ship Anchor" type="0x5619" from="encounters" sha="3133e079" -->
  <Object type="0x561a" id="New Ghost Ship">
      <Enemy />
      <Class>Character</Class>
      <DisplayId>Ghost Ship</DisplayId>
      <AnimatedTexture>
        <File>charsVeteran16x16</File>
        <Index>7</Index>
      </AnimatedTexture>
      <AltTexture id="1">
        <AnimatedTexture>
          <File>charsVeteran16x16</File>
          <Index>6</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="2">
        <AnimatedTexture>
          <File>charsVeteran16x16</File>
          <Index>7</Index>
        </AnimatedTexture>
        <Effect particle="SwirlingMist" cooldown="0.2">XMLEffect</Effect>
      </AltTexture>
      <HitSound>monster/stone_walls_death</HitSound>
      <DeathSound>monster/flaming_skulls_death</DeathSound>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>130</Size>
      <ShadowSize>100</ShadowSize>
      <MaxHitPoints>60000</MaxHitPoints>
      <Defense>40</Defense>
      <Exp>25000</Exp>
      <BXP>75000</BXP>
      <RealmScore>2000</RealmScore>
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <Flying />
      <Hero />
      <Level>20</Level>
      <Quest />
      <HealthBarBoss />
      <God />
      <TrackLoot />
      <StasisImmune />
      <StunImmune />
      <ParalyzeImmune />
      <PetrifyImmune />
      <KeepDamageRecord />
      <Projectile id="0">
        <ObjectId>Cannonball</ObjectId>
        <Damage>80</Damage>
        <Speed>60</Speed>
        <Size>80</Size>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Giant Cannonball</ObjectId>
        <Damage>250</Damage>
        <Speed>40</Speed>
        <Size>180</Size>
        <LifetimeMS>4000</LifetimeMS>
        <MultiHit />
      </Projectile>
      <SoulboundDust threshold="0.002" prob="1" dustMin="5" dustMax="15" seasonalBonus="0.15">greenDust</SoulboundDust>
      <KillStat stat="UndeadKills" />
      <KillStat stat="EncounterKills" />
      <DamageBasedXP />
      <Presentation>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <!--@exalt Object id="New Kogbold Hard Creator" type="0x5658" from="encounters" sha="2577d338" -->
  <!--@exalt Object id="New GC Encounter Gauntlet Controller" type="0x5679" from="encounters" sha="a998846b" -->
  <!--@exalt Object id="New GC Enc Boss" type="0x567A" from="encounters" sha="be37e038" -->
  <Object type="0x567B" id="New EH Event Hive Summoner">
      <Class>Character</Class>
      <Texture>
        <File>invisible</File>
        <Index>0</Index>
      </Texture>
      <NoMiniMap />
      <Size>0</Size>
      <ShadowSize>0</ShadowSize>
      <Enemy />
      <Encounter terrain="FloralEscape,SanguineForest" aliveMax="1" />
      <PerRealmMax>1</PerRealmMax>
      <Hero />
      <Invincible />
      <Labels>ENEMY,MINION,ENCOUNTER,EH Event Hive Summoner</Labels>
    </Object>
  <!--@exalt Object id="New EH Red Loot" type="0x567C" from="encounters" sha="a60f28b9" -->
  <!--@exalt Object id="New EH Blue Loot" type="0x567D" from="encounters" sha="03c16a61" -->
  <!--@exalt Object id="New EH Yellow Loot" type="0x567E" from="encounters" sha="91dd1c19" -->
  <!--@exalt Object id="New EH Red Minor Loot" type="0x567F" from="encounters" sha="18619e2d" -->
  <!--@exalt Object id="New EH Blue Minor Loot" type="0x5680" from="encounters" sha="5b7c4a6f" -->
  <!--@exalt Object id="New EH Yellow Minor Loot" type="0x5681" from="encounters" sha="fc76a0ac" -->
  <!--@exalt Object id="New LH Lost Sentry" type="0x5682" from="encounters" sha="8a33e0a0" -->
  <!--@exalt Object id="New MV Event Shrine" type="0x5683" from="encounters" sha="8e66021c" -->
  <!--@exalt Object id="New Temple Encounter" type="0x5684" from="encounters" sha="05c3bc06" -->
  <!--@exalt Object id="New Jade Statue" type="0x5685" from="encounters" sha="40e04490" -->
  <!--@exalt Object id="New Garnet Statue" type="0x5686" from="encounters" sha="4411a8f6" -->
</Objects>
<!-- Last modified by raymond at 7:45 AM EST December 27th, 2026 -->
