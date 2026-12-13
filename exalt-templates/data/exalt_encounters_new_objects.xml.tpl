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
  <!--@exalt Object id="New LOD Rock Dragon Head" type="0x55df" from="encounters" sha="fdbd0adc" -->
  <!--@exalt Object id="New LOD Rock Dragon Leader 1" type="0x55e0" from="encounters" sha="da3e45ac" -->
  <!--@exalt Object id="New LOD Rock Dragon Leader 2" type="0x55e1" from="encounters" sha="4f754da3" -->
  <!--@exalt Object id="New LOD Rock Dragon Cleanup" type="0x55e2" from="encounters" sha="a7b893ca" -->
  <!--@exalt Object id="New LOD Rock Dragon Body" type="0x55e3" from="encounters" sha="502700c4" -->
  <!--@exalt Object id="New LOD Rock Dragon Body Eye" type="0x55e4" from="encounters" sha="17b77c27" -->
  <!--@exalt Object id="New LOD Rock Dragon Bomb" type="0x55e5" from="encounters" sha="84acffd8" -->
  <!--@exalt Object id="New LOD Rock Dragon Bomb Eye" type="0x55e6" from="encounters" sha="a0c85638" -->
  <!--@exalt Object id="New LOD Rock Dragon Tail" type="0x55e7" from="encounters" sha="05ff1a51" -->
  <!--@exalt Object id="New LOD Rock Dragon Bat" type="0x55e8" from="encounters" sha="b167b313" -->
  <Object type="0x55ec" id="New Lord of the Lost Lands">
      <DisplayId>Lord of the Lost Lands</DisplayId>
      <Group>New Knights of the Lost Lands</Group>
      <Level>20</Level>
      <Enemy />
      <Class>Character</Class>
      <Hero />
      <RealmScore>2000</RealmScore>
      <Quest />
      <HealthBarBoss />
      <God />
      <KeepDamageRecord />
      <Encounter terrain="RunicTundra" aliveMax="1" />
      <Color>0x8F04A8</Color>
      <MinimapIcon piece="Boss" />
      <StasisImmune />
      <TrackLoot />
      <PerRealmMax>2</PerRealmMax>
      <AnimatedTexture>
        <File>sorcEncountersChars16x16</File>
        <Index>67</Index>
      </AnimatedTexture>
      <AltTexture id="1">
        <AnimatedTexture>
          <File>exaltChars16x16dEncounters</File>
          <Index>15</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="2">
        <AnimatedTexture>
          <File>exaltChars16x16dEncounters</File>
          <Index>16</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="3">
        <AnimatedTexture>
          <File>exaltChars16x16dEncounters</File>
          <Index>17</Index>
        </AnimatedTexture>
      </AltTexture>
      <AltTexture id="4">
        <AnimatedTexture>
          <File>exaltChars16x16dEncounters</File>
          <Index>18</Index>
        </AnimatedTexture>
      </AltTexture>
      <HitSound>monster/golems_hit</HitSound>
      <DeathSound>monster/beholder_death</DeathSound>
      <MaxHitPoints>60000</MaxHitPoints>
      <Projectile id="0">
        <ObjectId>White Beam</ObjectId>
        <Speed>83</Speed>
        <Damage>95</Damage>
        <Size>80</Size>
        <LifetimeMS>2000</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Vortex</ObjectId>
        <Speed>35</Speed>
        <Damage>250</Damage>
        <Size>300</Size>
        <LifetimeMS>5000</LifetimeMS>
        <MultiHit />
        <PassesCover />
        <Amplitude>0.1</Amplitude>
        <Frequency>50</Frequency>
        <ConditionEffect duration="5">Bleeding</ConditionEffect>
      </Projectile>
      <CustomHitbox x="0" y="0" scale="2.0" />
      <Size>140</Size>
      <Defense>30</Defense>
      <Exp>35000</Exp>
      <BXP>175000</BXP>
      <SoulboundDust threshold="0.002" prob="1" dustMin="3" dustMax="7" seasonalBonus="0.15">purpleDust</SoulboundDust>
      <KillStat stat="HumanoidKills" />
      <KillStat stat="EncounterKills" />
      <KillStat stat="GodKills" />
      <DamageBasedXP />
      <Labels>ENCOUNTER,Lord of the Lost Lands,VETERAN_ENCOUNTER</Labels>
      <Presentation>
        <Style id="SetAlt3">
          <StyleStep altTextureId="3">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt1">
          <StyleStep altTextureId="1">SetAltTexture</StyleStep>
        </Style>
        <Style id="SetAlt2">
          <StyleStep altTextureId="2">SetAltTexture</StyleStep>
        </Style>
      </Presentation>
    </Object>
  <Object type="0x55ed" id="New Protection Crystal">
      <DisplayId>Protection Crystal</DisplayId>
      <Group>New Knights of the Lost Lands</Group>
      <Enemy />
      <Class>Character</Class>
      <StasisImmune />
      <AnimatedTexture>
        <File>exaltChars8x8dEncounters</File>
        <Index>13</Index>
      </AnimatedTexture>
      <HitSound>monster/dragons_hit</HitSound>
      <DeathSound>monster/flying_brain_death</DeathSound>
      <MaxHitPoints>5000</MaxHitPoints>
      <Projectile id="0">
        <ObjectId>Ice Burst</ObjectId>
        <Speed>60</Speed>
        <Damage>75</Damage>
        <Size>80</Size>
        <LifetimeMS>1200</LifetimeMS>
      </Projectile>
      <Size>120</Size>
      <Defense>15</Defense>
      <Exp>0</Exp>
      <KillStat stat="StructureKills" />
    </Object>
  <Object type="0x55ee" id="New Knight of the Lost Lands">
      <DisplayId>Knight of the Lost Lands</DisplayId>
      <Group>New Knights of the Lost Lands</Group>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>exaltChars8x8rEncounters</File>
        <Index>10</Index>
      </AnimatedTexture>
      <HitSound>monster/skeletons_hit</HitSound>
      <DeathSound>monster/dwarves_death</DeathSound>
      <MaxHitPoints>2500</MaxHitPoints>
      <Projectile id="0">
        <ObjectId>Pink Blast</ObjectId>
        <Speed>75</Speed>
        <Damage>50</Damage>
        <Size>80</Size>
        <LifetimeMS>1500</LifetimeMS>
      </Projectile>
      <Size>100</Size>
      <Defense>0</Defense>
      <Exp>19</Exp>
      <BXP>90</BXP>
      <KillStat stat="HumanoidKills" />
    </Object>
  <Object type="0x55ef" id="New Guardian of the Lost Lands">
      <DisplayId>Guardian of the Lost Lands</DisplayId>
      <Group>New Knights of the Lost Lands</Group>
      <Enemy />
      <Class>Character</Class>
      <AnimatedTexture>
        <File>exaltChars16x16dEncounters</File>
        <Index>19</Index>
      </AnimatedTexture>
      <HitSound>monster/dwarves_hit</HitSound>
      <DeathSound>monster/flying_brain_death</DeathSound>
      <MaxHitPoints>8000</MaxHitPoints>
      <Projectile id="0">
        <ObjectId>Blue Blast</ObjectId>
        <Speed>60</Speed>
        <Damage>60</Damage>
        <Size>100</Size>
        <LifetimeMS>1800</LifetimeMS>
      </Projectile>
      <Projectile id="1">
        <ObjectId>Ice Triangle</ObjectId>
        <Speed>60</Speed>
        <Damage>50</Damage>
        <Size>100</Size>
        <LifetimeMS>2000</LifetimeMS>
        <ConditionEffect duration="3">Slowed</ConditionEffect>
      </Projectile>
      <Size>100</Size>
      <Defense>10</Defense>
      <Exp>39</Exp>
      <BXP>185</BXP>
      <KillStat stat="HumanoidKills" />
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
      <Encounter terrain="Abandoned" aliveMax="1" />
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
  <!--@exalt Object id="New Horrid Reaper" type="0x55f2" from="encounters" sha="03967978" -->
  <!--@exalt Object id="New Skull Shrine" type="0x55f3" from="encounters" sha="b5263b9b" -->
  <!--@exalt Object id="New Red Flaming Skull" type="0x55f4" from="encounters" sha="0783d950" -->
  <!--@exalt Object id="New Blue Flaming Skull" type="0x55f5" from="encounters" sha="06f425fd" -->
  <!--@exalt Object id="New Pumpkin Shrine" type="0x55f6" from="encounters" sha="1a431495" -->
  <!--@exalt Object id="New Green Floating Pumpkin" type="0x55f7" from="encounters" sha="0704450d" -->
  <!--@exalt Object id="New Blue Floating Pumpkin" type="0x55f8" from="encounters" sha="d81c01cd" -->
  <!--@exalt Object id="New Turkey God" type="0x55fd" from="encounters" sha="90574521" -->
  <!--@exalt Object id="New Turkey God Overseer" type="0x55fe" from="encounters" sha="51710fa9" -->
  <!--@exalt Object id="New Turkey God Defender" type="0x55ff" from="encounters" sha="415babd3" -->
  <!--@exalt Object id="New Turkey God Blaster" type="0x5600" from="encounters" sha="83f7d72a" -->
  <!--@exalt Object id="New Pentaract Eye" type="0x5601" from="encounters" sha="354b8a27" -->
  <!--@exalt Object id="New Pentaract Tower" type="0x5602" from="encounters" sha="c1b132cc" -->
  <!--@exalt Object id="New Pentaract" type="0x5603" from="encounters" sha="7ca8ef93" -->
  <!--@exalt Object id="New Pentaract Tower Corpse" type="0x5604" from="encounters" sha="6d2ee4d9" -->
  <!--@exalt Object id="New Pentaract Tower Ultra" type="0x5605" from="encounters" sha="8032540b" -->
  <!--@exalt Object id="New Hermit WaterDrain" type="0x5606" from="encounters" sha="65c9710e" -->
  <!--@exalt Object id="New Hermit God" type="0x5607" from="encounters" sha="d7f34f69" -->
  <!--@exalt Object id="New Hermit Minion" type="0x5608" from="encounters" sha="d051c65a" -->
  <!--@exalt Object id="New Whirlpool" type="0x5609" from="encounters" sha="bb07f7fd" -->
  <!--@exalt Object id="New Hermit God Tentacle" type="0x560a" from="encounters" sha="ad86a91c" -->
  <!--@exalt Object id="New Hermit God Tentacle Spawner" type="0x560b" from="encounters" sha="8a9188a6" -->
  <!--@exalt Object id="New Hermit God Drop" type="0x560c" from="encounters" sha="726cc659" -->
  <!--@exalt Object id="New Zombie Horde" type="0x560d" from="encounters" sha="17e9aaf6" -->
  <!--@exalt Object id="New Bonegrind 2" type="0x560e" from="encounters" sha="555a152f" -->
  <!--@exalt Object id="New Horde Spawner" type="0x560f" from="encounters" sha="4a6b5f84" -->
  <!--@exalt Object id="New Beach Bum" type="0x5612" from="encounters" sha="83b4c401" -->
  <!--@exalt Object id="New Water Mine" type="0x5613" from="encounters" sha="02ac6ad4" -->
  <!--@exalt Object id="New Water Mine Path" type="0x5614" from="encounters" sha="5ce4d4de" -->
  <!--@exalt Object id="New Beach Spectre" type="0x5615" from="encounters" sha="13330672" -->
  <!--@exalt Object id="New Beach Spectre Spawner" type="0x5616" from="encounters" sha="a47efdc4" -->
  <!--@exalt Object id="New Tempest Cloud" type="0x5617" from="encounters" sha="2aba40d3" -->
  <!--@exalt Object id="New Vengeful Spirit" type="0x5618" from="encounters" sha="ce02df9d" -->
  <!--@exalt Object id="New Ghost Ship Anchor" type="0x5619" from="encounters" sha="3133e079" -->
  <!--@exalt Object id="New Ghost Ship" type="0x561a" from="encounters" sha="ffb5ecc9" -->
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
<!-- Last modified by raymond at 5:17 PM EST December 12th, 2026 -->
