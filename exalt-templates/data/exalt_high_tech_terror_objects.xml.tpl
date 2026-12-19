<Objects>
  <!--@exalt Object id="Goo Splat" type="0xb51f" from="highTechTerrorObjects" sha="87cac5ab" -->
  <!--@exalt Object id="Goo Spike" type="0xb520" from="highTechTerrorObjects" sha="3c0f6d7d" -->
  <!--@exalt Object id="Goo Spit" type="0xb521" from="highTechTerrorObjects" sha="b4661d92" -->
  <!--@exalt Object id="Goo Blast" type="0xb522" from="highTechTerrorObjects" sha="8e9cb4d6" -->
  <!--@exalt Object id="Goo Wave" type="0xb523" from="highTechTerrorObjects" sha="ac9aa4e3" -->
  <!--@exalt Object id="Goo Spinner" type="0xb524" from="highTechTerrorObjects" sha="69c1cb75" -->
  <!--@exalt Object id="Psychic Shot Red" type="0xb527" from="highTechTerrorObjects" sha="20f041c4" -->
  <!--@exalt Object id="Psychic Shot Yellow" type="0xb528" from="highTechTerrorObjects" sha="03264907" -->
  <!--@exalt Object id="Psychic Shot Green" type="0xb529" from="highTechTerrorObjects" sha="c355bd98" -->
  <!--@exalt Object id="Psychic Shot Cyan" type="0xb52a" from="highTechTerrorObjects" sha="d0f8d5ff" -->
  <!--@exalt Object id="Psychic Shot Blue" type="0xb52b" from="highTechTerrorObjects" sha="0ed03df5" -->
  <!--@exalt Object id="Psychic Shot Pink" type="0xb52c" from="highTechTerrorObjects" sha="efc5f81a" -->
  <!--@exalt Object id="Psychic Shot Pale" type="0xb52d" from="highTechTerrorObjects" sha="20d4a2c8" -->
  <!--@exalt Object id="Psychic Spear" type="0xb52e" from="highTechTerrorObjects" sha="a6f891d3" -->
  <!--@exalt Object id="Psychic Blob" type="0x2f33" from="highTechTerrorObjects" sha="7071f75c" -->
  <!--@exalt Object id="Psychic Spike" type="0x2f34" from="highTechTerrorObjects" sha="a9db3b9b" -->
  <!--@exalt Object id="Psychic Spinner" type="0x2f35" from="highTechTerrorObjects" sha="decbf4b1" -->
  <!--@exalt Object id="Psychic Wheel" type="0x2f36" from="highTechTerrorObjects" sha="7f102a67" -->
  <!--@exalt Object id="Psychic Blast" type="0x2f37" from="highTechTerrorObjects" sha="4cc945f1" -->
  <!--@exalt Object id="Psychic Wave" type="0x2f38" from="highTechTerrorObjects" sha="0593a9a5" -->
  <!--@exalt Object id="Energy Bolt" type="0x2f3a" from="highTechTerrorObjects" sha="e27a53d2" -->
  <!--@exalt Object id="Energy Spike" type="0x2f3b" from="highTechTerrorObjects" sha="04acabcb" -->
  <!--@exalt Object id="Energy Shock" type="0x2f3c" from="highTechTerrorObjects" sha="c083e452" -->
  <!--@exalt Object id="Energy Wheel" type="0x2f3f" from="highTechTerrorObjects" sha="79b4dac2" -->
  <!--@exalt Object id="Energy Blast" type="0x2f40" from="highTechTerrorObjects" sha="7495cf6d" -->
  <!--@exalt Object id="M.E.R.V." type="0x2f50" from="highTechTerrorObjects" sha="a164306c" -->
  <Object type="0x2f5a" id="HTT Turret TL">
      <DisplayId>T.U.R.R.E.T.</DisplayId>
      <Class>Character</Class>
      <Enemy />
      <Model>GasEmitter</Model>
      <Texture>
        <File>exaltLofiObjBig</File>
        <Index>0x3e</Index>
      </Texture>
      <NoMiniMap />
      <Invincible />
      <Size>100</Size>
      <Projectile id="0">
        <ObjectId>Energy Charge</ObjectId>
        <Damage>150</Damage>
        <Speed>25</Speed>
        <Acceleration>20</Acceleration>
        <AccelerationDelay>900</AccelerationDelay>
        <SpeedClamp>60</SpeedClamp>
        <LifetimeMS>6000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Energy Blast</ObjectId>
        <Damage>0</Damage>
        <Speed>50</Speed>
        <Acceleration>100</Acceleration>
        <AccelerationDelay>500</AccelerationDelay>
        <SpeedClamp>100</SpeedClamp>
        <LifetimeMS>1000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Energy Shot</ObjectId>
        <Damage>0</Damage>
        <Speed>80</Speed>
        <LifetimeMS>10000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Labels>ENEMY</Labels>
    </Object>
  <Object type="0x2f5b" id="HTT Turret TR">
      <DisplayId>T.U.R.R.E.T.</DisplayId>
      <Class>Character</Class>
      <Enemy />
      <Model>GasEmitter</Model>
      <Texture>
        <File>exaltLofiObjBig</File>
        <Index>0x3e</Index>
      </Texture>
      <NoMiniMap />
      <Invincible />
      <Size>100</Size>
      <Projectile id="0">
        <ObjectId>Energy Charge</ObjectId>
        <Damage>150</Damage>
        <Speed>25</Speed>
        <Acceleration>20</Acceleration>
        <AccelerationDelay>900</AccelerationDelay>
        <SpeedClamp>60</SpeedClamp>
        <LifetimeMS>6000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Energy Blast</ObjectId>
        <Damage>0</Damage>
        <Speed>50</Speed>
        <Acceleration>100</Acceleration>
        <AccelerationDelay>500</AccelerationDelay>
        <SpeedClamp>100</SpeedClamp>
        <LifetimeMS>1000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Energy Shot</ObjectId>
        <Damage>0</Damage>
        <Speed>80</Speed>
        <LifetimeMS>10000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Labels>ENEMY</Labels>
    </Object>
  <Object type="0x2f5c" id="HTT Turret BL">
      <DisplayId>T.U.R.R.E.T.</DisplayId>
      <Class>Character</Class>
      <Enemy />
      <Model>GasEmitter</Model>
      <Texture>
        <File>exaltLofiObjBig</File>
        <Index>0x3e</Index>
      </Texture>
      <NoMiniMap />
      <Invincible />
      <Size>100</Size>
      <Projectile id="0">
        <ObjectId>Energy Charge</ObjectId>
        <Damage>150</Damage>
        <Speed>25</Speed>
        <Acceleration>20</Acceleration>
        <AccelerationDelay>900</AccelerationDelay>
        <SpeedClamp>60</SpeedClamp>
        <LifetimeMS>6000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Energy Blast</ObjectId>
        <Damage>0</Damage>
        <Speed>50</Speed>
        <Acceleration>100</Acceleration>
        <AccelerationDelay>500</AccelerationDelay>
        <SpeedClamp>100</SpeedClamp>
        <LifetimeMS>1000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Energy Shot</ObjectId>
        <Damage>0</Damage>
        <Speed>80</Speed>
        <LifetimeMS>10000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Labels>ENEMY</Labels>
    </Object>
  <Object type="0x2f5d" id="HTT Turret BR">
      <DisplayId>T.U.R.R.E.T.</DisplayId>
      <Class>Character</Class>
      <Enemy />
      <Model>GasEmitter</Model>
      <Texture>
        <File>exaltLofiObjBig</File>
        <Index>0x3e</Index>
      </Texture>
      <NoMiniMap />
      <Invincible />
      <Size>100</Size>
      <Projectile id="0">
        <ObjectId>Energy Charge</ObjectId>
        <Damage>150</Damage>
        <Speed>25</Speed>
        <Acceleration>20</Acceleration>
        <AccelerationDelay>900</AccelerationDelay>
        <SpeedClamp>60</SpeedClamp>
        <LifetimeMS>6000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
      </Projectile>
      <Projectile id="1">
        <ObjectId>Energy Blast</ObjectId>
        <Damage>0</Damage>
        <Speed>50</Speed>
        <Acceleration>100</Acceleration>
        <AccelerationDelay>500</AccelerationDelay>
        <SpeedClamp>100</SpeedClamp>
        <LifetimeMS>1000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ArmorPiercing />
        <Boomerang />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Projectile id="2">
        <ObjectId>Energy Shot</ObjectId>
        <Damage>0</Damage>
        <Speed>80</Speed>
        <LifetimeMS>10000</LifetimeMS>
        <Size>100</Size>
        <MultiHit />
        <ConditionEffect duration="2">Dazed</ConditionEffect>
      </Projectile>
      <Labels>ENEMY</Labels>
    </Object>
  <!--@exalt Object id="HTT Tentacle NW" type="0x2f5e" from="highTechTerrorObjects" sha="5f390f5a" -->
  <!--@exalt Object id="HTT Tentacle N" type="0x2f5f" from="highTechTerrorObjects" sha="f2b558bd" -->
  <!--@exalt Object id="HTT Tentacle NE" type="0x2f60" from="highTechTerrorObjects" sha="e425c523" -->
  <!--@exalt Object id="HTT Tentacle W" type="0x2f61" from="highTechTerrorObjects" sha="9cf924a9" -->
  <!--@exalt Object id="HTT Tentacle E" type="0x2f62" from="highTechTerrorObjects" sha="0c89f9d2" -->
  <!--@exalt Object id="HTT Tentacle SW" type="0x2f63" from="highTechTerrorObjects" sha="782433ec" -->
  <!--@exalt Object id="HTT Tentacle S" type="0x2f64" from="highTechTerrorObjects" sha="f5af58db" -->
  <!--@exalt Object id="HTT Tentacle SE" type="0x2f65" from="highTechTerrorObjects" sha="5c3900ca" -->
  <!--@exalt Object id="A.E.G.I.S. 1" type="0x3d7b" from="highTechTerrorObjects" sha="836e3d2f" -->
  <!--@exalt Object id="A.E.G.I.S. 2" type="0x3d7c" from="highTechTerrorObjects" sha="8507f0ab" -->
  <!--@exalt Object id="HTT Guide 1" type="0x3d7d" from="highTechTerrorObjects" sha="6269ee0a" -->
  <!--@exalt Object id="HTT Guide 2" type="0x3d7e" from="highTechTerrorObjects" sha="c2295e90" -->
  <!--@exalt Object id="HTT Tentacle NW Defend" type="0x3d81" from="highTechTerrorObjects" sha="a349ddf4" -->
  <!--@exalt Object id="HTT Tentacle N Defend" type="0x3d82" from="highTechTerrorObjects" sha="cd507de1" -->
  <!--@exalt Object id="HTT Tentacle NE Defend" type="0x3d83" from="highTechTerrorObjects" sha="37bea07f" -->
  <!--@exalt Object id="HTT Tentacle W Defend" type="0x3d84" from="highTechTerrorObjects" sha="e0c45aa4" -->
  <!--@exalt Object id="HTT Tentacle E Defend" type="0x3d85" from="highTechTerrorObjects" sha="3740d6a1" -->
  <!--@exalt Object id="HTT Tentacle SW Defend" type="0x3d86" from="highTechTerrorObjects" sha="eba2ed24" -->
  <!--@exalt Object id="HTT Tentacle S Defend" type="0x3d87" from="highTechTerrorObjects" sha="17a77f06" -->
  <!--@exalt Object id="HTT Tentacle SE Defend" type="0x3d88" from="highTechTerrorObjects" sha="4a43cab3" -->
  <!--@exalt Object id="HTT Goo Burst" type="0x3d92" from="highTechTerrorObjects" sha="f0302709" -->
  <!--@exalt Object id="HTT Vat Switch NW" type="0x3d68" from="highTechTerrorObjects" sha="a8d9798f" -->
  <!--@exalt Object id="HTT Vat Switch N" type="0x2f43" from="highTechTerrorObjects" sha="d8f56752" -->
  <!--@exalt Object id="HTT Vat Switch NE" type="0x2f44" from="highTechTerrorObjects" sha="f7f9ea87" -->
  <!--@exalt Object id="HTT Vat Switch W" type="0x2f45" from="highTechTerrorObjects" sha="2cc87865" -->
  <!--@exalt Object id="HTT Vat Switch M" type="0x2f46" from="highTechTerrorObjects" sha="d1557a36" -->
  <!--@exalt Object id="HTT Vat Switch E" type="0x2f47" from="highTechTerrorObjects" sha="79007324" -->
  <!--@exalt Object id="HTT Vat Switch SW" type="0x2f48" from="highTechTerrorObjects" sha="27650f4b" -->
  <!--@exalt Object id="HTT Vat Switch S" type="0x2f49" from="highTechTerrorObjects" sha="cf2fddad" -->
  <!--@exalt Object id="HTT Vat Switch SE" type="0x2f4a" from="highTechTerrorObjects" sha="7f5601e5" -->
  <!--@exalt Object id="HTT Manager" type="0x3d74" from="highTechTerrorObjects" sha="bb22bfbf" -->
  <!--@exalt Object id="HTT Vat Controller NW" type="0x3d69" from="highTechTerrorObjects" sha="547027c3" -->
  <!--@exalt Object id="HTT Vat Controller N" type="0x3d6a" from="highTechTerrorObjects" sha="7afd5779" -->
  <!--@exalt Object id="HTT Vat Controller NE" type="0x3d6b" from="highTechTerrorObjects" sha="b18609ec" -->
  <!--@exalt Object id="HTT Vat Controller W" type="0x3d6c" from="highTechTerrorObjects" sha="6bd9c073" -->
  <!--@exalt Object id="HTT Vat Controller M" type="0x3d6d" from="highTechTerrorObjects" sha="cf0d4f32" -->
  <!--@exalt Object id="HTT Vat Controller E" type="0x3d6e" from="highTechTerrorObjects" sha="9dbca490" -->
  <!--@exalt Object id="HTT Vat Controller SW" type="0x3d6f" from="highTechTerrorObjects" sha="e0f3466d" -->
  <!--@exalt Object id="HTT Vat Controller S" type="0x3d70" from="highTechTerrorObjects" sha="da3e7851" -->
  <!--@exalt Object id="HTT Vat Controller SE" type="0x3d71" from="highTechTerrorObjects" sha="4507f771" -->
  <!--@exalt Object id="HTT Vat Blue Point" type="0x2f4b" from="highTechTerrorObjects" sha="206f735a" -->
  <!--@exalt Object id="HTT Alarm" type="0x3d75" from="highTechTerrorObjects" sha="42e83c1a" -->
  <!--@exalt Object id="HTT Laser Marker" type="0x3d7f" from="highTechTerrorObjects" sha="a968bb83" -->
  <!--@exalt Object id="HTT Vat Blue Bubbles" type="0x2f4c" from="highTechTerrorObjects" sha="c2080aa3" -->
  <!--@exalt Object id="HTT Vat Transition Bubbles 1" type="0x2f4d" from="highTechTerrorObjects" sha="1805a5b9" -->
  <!--@exalt Object id="HTT Vat Transition Bubbles 2" type="0x2f4e" from="highTechTerrorObjects" sha="927828cc" -->
  <!--@exalt Object id="HTT Vat Green Bubbles" type="0x2f4f" from="highTechTerrorObjects" sha="fdc68033" -->
  <!--@exalt Object id="HTT Lane Controller" type="0x2f51" from="highTechTerrorObjects" sha="f1a5533c" -->
  <!--@exalt Object id="HTT Lane Spawner TL" type="0x2f52" from="highTechTerrorObjects" sha="fe62ac44" -->
  <!--@exalt Object id="HTT Lane Spawner TR" type="0x2f53" from="highTechTerrorObjects" sha="eab980a1" -->
  <!--@exalt Object id="HTT Lane Spawner BL" type="0x2f54" from="highTechTerrorObjects" sha="168db395" -->
  <!--@exalt Object id="HTT Lane Spawner BR" type="0x2f55" from="highTechTerrorObjects" sha="e0a983b7" -->
  <!--@exalt Object id="HTT Lane Spawner LU" type="0x2f56" from="highTechTerrorObjects" sha="d4324f60" -->
  <!--@exalt Object id="HTT Lane Spawner LD" type="0x2f57" from="highTechTerrorObjects" sha="569e1e20" -->
  <!--@exalt Object id="HTT Lane Spawner RU" type="0x2f58" from="highTechTerrorObjects" sha="c3cae032" -->
  <!--@exalt Object id="HTT Lane Spawner RD" type="0x2f59" from="highTechTerrorObjects" sha="fa26e544" -->
  <!--@exalt Object id="HTT Lane Animation" type="0x3d80" from="highTechTerrorObjects" sha="26c55af7" -->
  <!--@exalt Object id="HTT Partial Catwalk" type="0x3d76" from="highTechTerrorObjects" sha="4df1d4cb" -->
  <!--@exalt Object id="HTT Partial Horizontal Catwalk" type="0x3d77" from="highTechTerrorObjects" sha="044fea3a" -->
  <!--@exalt Object id="HTT Partial Vertical Catwalk" type="0x3d78" from="highTechTerrorObjects" sha="dd9a5383" -->
  <!--@exalt Object id="HTT Wall Transition 1" type="0x3d79" from="highTechTerrorObjects" sha="39851b20" -->
  <!--@exalt Object id="HTT Wall Transition 2" type="0x3d7a" from="highTechTerrorObjects" sha="3198c2bf" -->
</Objects>
<!-- Last modified by raymond at 3:31 PM EST December 19th, 2026 -->
