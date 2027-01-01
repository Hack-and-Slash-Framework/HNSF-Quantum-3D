using Photon.Deterministic;
using System;
using System.Linq;
using Quantum;
using UnityEngine.Scripting.APIUpdating;

namespace HnSF.core.state.actions
{
    [Serializable]
    [MovedFrom(autoUpdateAPI: false, sourceClassName: "CreateAndDestroyWarningbox")]
    public unsafe partial class CreateAndDestroyTelegraphbox : HNSFStateAction
    {
        public bool autoDelete = true;
        public int identifier;
        public AssetRef<HitInfoBase> hitInfo;
        public bool isThrow;
        public int activeAtOffset;
        public int inactiveAtOffset;
        public byte dangerLevel;
        public byte responseDifficulty;
        
        public bool useExternalShapeConfig;
        [DrawIf(nameof(useExternalShapeConfig), true)]
        public AssetRef<Shape3DConfigOffsetRotation> externalShapeConfigReference;
        [DrawIf(nameof(useExternalShapeConfig), false)]
        public FPVector3 offset;
        [DrawIf(nameof(useExternalShapeConfig), false)]
        public FPVector3 rotation;
        [DrawIf(nameof(useExternalShapeConfig), false)]
        public Shape3DConfig shapeConfig = new();
        
        public override bool ExecuteAction(Frame frame, EntityRef entity, FP rangePercent,
            ref HNSFStateContext stateContext)
        {
            if (!frame.Unsafe.TryGetPointer<BoxCombatant>(entity, out var boxCombatant)
                || !frame.Unsafe.TryGetPointer<Transform3D>(entity, out var transform)) return false;

            if (autoDelete && rangePercent >= 1)
            {
                boxCombatant->DeleteTelegraphboxByID(frame, identifier);
                return false;
            }
            if (boxCombatant->TelegraphboxExistWithId(frame, identifier)) return false;
            
            
            var boxList = frame.ResolveList(boxCombatant->telegraphboxList);
            Shape3D shape;
            FPVector3 realOffset;
            FPVector3 realRotation;
            if (useExternalShapeConfig && frame.TryFindAsset(externalShapeConfigReference, out var externalShape2DConfig))
            {
                shape = externalShape2DConfig.shape.CreateShape(frame);
                realOffset = externalShape2DConfig.offset;
                realRotation = externalShape2DConfig.rotation;
            }
            else
            {
                shape = shapeConfig.CreateShape(frame);
                realOffset = offset;
                realRotation = rotation;
            }
                
            var physicsCollider = new PhysicsCollider3D
            {
                Layer = frame.SimulationConfig.layerTelegraphbox,
                IsTrigger = true,
                Shape = shape
            };
                
            var boxEntity = frame.Create();
            frame.Add(boxEntity, new Telegraphbox()
            {
                active = true, 
                owner = entity, 
                id = identifier,
                activeAt = frame.Number + activeAtOffset,
                inactiveAt = frame.Number + inactiveAtOffset,
                isThrow = isThrow,
                damageSourceInfoRef = hitInfo.Id,
                dangerLevel = dangerLevel,
                responseDifficulty = responseDifficulty
            });
            frame.Add(boxEntity, new Transform3D(){ Position = transform->Position + transform->TransformDirection(realOffset), Rotation = FPQuaternion.Euler(transform->EulerAngles + realRotation)});
            frame.Add(boxEntity, new Parented3D() { parent = entity, localOffset = realOffset, localEuler = realRotation });
            frame.Add(boxEntity, physicsCollider);
            boxList.Add(boxEntity);
            
            if (frame.Unsafe.TryGetPointer<WithAttackInstanceId>(entity, out var parentWithAttackInstanceId))
            {
                frame.Add(boxEntity, new WithAttackInstanceId()
                {
                    id = parentWithAttackInstanceId->id
                });
            }
            return false;
        }

        public override HNSFStateAction Copy()
        {
            return CopyTo(new CreateAndDestroyTelegraphbox());
        }

        public override HNSFStateAction CopyTo(HNSFStateAction target)
        {
            var t = target as CreateAndDestroyTelegraphbox;
            t.autoDelete = autoDelete;
            t.identifier = identifier;
            t.hitInfo = hitInfo;
            t.isThrow = isThrow;
            t.dangerLevel = dangerLevel;
            t.responseDifficulty = responseDifficulty;
            t.activeAtOffset = activeAtOffset;
            t.inactiveAtOffset = inactiveAtOffset;
            t.useExternalShapeConfig = useExternalShapeConfig;
            t.externalShapeConfigReference = externalShapeConfigReference;
            t.offset = offset;
            t.rotation = rotation;
            t.shapeConfig = new Shape3DConfig()
            {
                BoxExtents = shapeConfig.BoxExtents,
                CapsuleHeight = shapeConfig.CapsuleHeight,
                CapsuleRadius = shapeConfig.CapsuleRadius,
                SphereRadius = shapeConfig.SphereRadius,
                CompoundShapes = shapeConfig.CompoundShapes.ToArray(),
                IsPersistent = shapeConfig.IsPersistent,
                PositionOffset = shapeConfig.PositionOffset,
                RotationOffset = shapeConfig.RotationOffset,
                ShapeType = shapeConfig.ShapeType,
                UserTag = shapeConfig.UserTag
            };
            return base.CopyTo(target);
        }
    }
}
