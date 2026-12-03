using System;
using System.Collections.Generic;
using System.Linq;
using ShaderRevamp.Scripts.Frontend.TopView;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using WindowsImport.User32;

using static ShaderRevamp.Scripts.MortarPatternCalculator;
using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Behaviour to handle the actual wall facade (Side view) visuals in scene.
    /// This is the main class for the wall facade generation logic.
    /// On creation of a wall facade object, this class will calculate mortar positions accurately in C# side,
    /// and in parallel update the fragment shader responsible for actually drawing the wall facade on screen.
    /// Both the C# and fragment shader have the exact rules written inside them wth their own syntax, but they both follow the same rules.
    /// Although you might think it's redundant to have two different places doing the same rules, this was the only practical approach,
    /// to ensure that drawing a very large facade (1 million+ bricks) never slows down game view by being drawn by GPU,
    /// but at the same time we have actual brick measurements and snap positions analytically via CPU (Not possible on GPU).
    /// </summary>
    public class UnityWallFacade : MonoBehaviour
    {
        #region Fields & References

        [SerializeField] private Transform wallQuad;
        
        [SerializeField] private Renderer faultyLayerRenderer;
        [SerializeField] private MeshFilter faultyLayerMeshFilter;
        
        [SerializeField] private Renderer removedAreaLayerRenderer;
        [SerializeField] private MeshFilter removedAreaLayerMeshFilter;
        
        [SerializeField] private Renderer bottomBaseMortarRenderer;

        [SerializeField] internal WallPartSegment[] allPartSegments;
        [SerializeField] internal RowBricksData[] allRowBrickDataSets;
        
        private float InitializedLengthMm { get; set; }
        private bool IsLengthMmChanged { get; set; }
        
        internal bool StartWithHalfBrick 
        { 
            // get => WallData.startWithHalfBrick; 
            set 
            { 
                WallData.isRow0StartWithHalfBrick = value;
                UpdateFragmentShader();
            } 
        }
        
        internal float ToChangeToLengthMm { get; set; }
        
        internal bool IsLeftOpen { get; set; }
        internal bool IsRightOpen { get; set; }

        internal WallData WallData;

        internal UnityTopViewWallSegment TopViewDrawingLine;

        internal UnityWallFacade ConnectedStartSideWall;
        internal UnityWallFacade ConnectedEndSideWall;

        internal List<UnityRectCutout> UnityRectCutouts = new();
        internal List<UnityMotionJoint> UnityMotionJoints = new();
        internal readonly List<UnityReferenceGridLine> UnityReferenceGridLinesHorizontal = new();
        internal readonly List<UnityReferenceGridLine> UnityReferenceGridLinesVertical = new();
        internal UnityPitchCutout UnityPitchCutoutLeft;
        internal UnityPitchCutout UnityPitchCutoutRight;

        // Texture storage
        private Texture2D _rectCutoutDataTexture;
        private Texture2D _motionJointDataTexture;

        // Positioning system
        internal NearestMotionJointSnapData? HoveredMotionJointSnapData;
        internal NewReferenceGridLineData? HoveredReferenceGridLineData;
        internal Vector2? HoveredHalfBrickPosition;
        internal Vector2? HoveredLoosePosition;

        internal int HighlightedBrickId = -1;

        // Components
        private Material _wallMaterial;
        private MeshRenderer _meshRenderer;
        private MeshFilter _meshFilter;
        private Transform _originSprite;
        
        private BrickWallFacadeManager _wallFacadeManager;
        private InterfaceManager _interfaceManager;
        
        private CommandBuffer _faultyBrickCommandBuffer;
        private Mesh _faultyBrickQuad;
        private Material _faultyBrickMaterial;
        
        private bool _isLastSegmentCutBricks;

        #region Shader Property ID Caches

        private static readonly int BrickColor = Shader.PropertyToID("_BrickColor");
        private static readonly int MortarColor = Shader.PropertyToID("_MortarColor");
        private static readonly int HighlightColor = Shader.PropertyToID("_HighlightColor");
        
        private static readonly int RectCutoutLLintelColor = Shader.PropertyToID("_RectCutoutLLintelColor");
        private static readonly int RectCutoutTLintelColor = Shader.PropertyToID("_RectCutoutTLintelColor");
        
        private static readonly int BrickLength = Shader.PropertyToID("_BrickLength");
        private static readonly int BrickHeight = Shader.PropertyToID("_BrickHeight");
        private static readonly int MortarThickness = Shader.PropertyToID("_MortarThickness");
        private static readonly int MotionJointThickness = Shader.PropertyToID("_MotionJointThickness");
        private static readonly int WallLength = Shader.PropertyToID("_WallLength");
        private static readonly int WallHeight = Shader.PropertyToID("_WallHeight");
        private static readonly int HighlightBrickId = Shader.PropertyToID("_HighlightBrickId");
        
        private static readonly int HasLeftPitchCutout = Shader.PropertyToID("_HasLeftPitchCutout");
        private static readonly int LeftPitchCutoutPitchTan = Shader.PropertyToID("_LeftPitchCutoutPitchTan");
        private static readonly int LeftPitchCutoutWallTopCornerPointMeters = Shader.PropertyToID("_LeftPitchCutoutWallTopCornerPointMeters");
        private static readonly int LeftPitchCutoutWallCenterOffsetPointMm = Shader.PropertyToID("_LeftPitchCutoutWallCenterOffsetPointMm");
        private static readonly int LeftPitchCutoutWallLevelHeightPointMeters = Shader.PropertyToID("_LeftPitchCutoutWallLevelHeightPointMeters");
        
        private static readonly int HasRightPitchCutout = Shader.PropertyToID("_HasRightPitchCutout");
        private static readonly int RightPitchCutoutPitchTan = Shader.PropertyToID("_RightPitchCutoutPitchTan");
        private static readonly int RightPitchCutoutWallTopCornerPointMeters = Shader.PropertyToID("_RightPitchCutoutWallTopCornerPointMeters");
        private static readonly int RightPitchCutoutWallCenterOffsetPointMm = Shader.PropertyToID("_RightPitchCutoutWallCenterOffsetPointMm");
        private static readonly int RightPitchCutoutWallLevelHeightPointMeters = Shader.PropertyToID("_RightPitchCutoutWallLevelHeightPointMeters");
        
        private static readonly int MinimumBrickLength = Shader.PropertyToID("_MinimumBrickLength");
        private static readonly int RectCutoutDataTexture = Shader.PropertyToID("_RectCutoutDataTexture");
        private static readonly int RectCutoutCount = Shader.PropertyToID("_RectCutoutCount");
        private static readonly int MotionJointDataTexture = Shader.PropertyToID("_MotionJointDataTexture");
        private static readonly int MotionJointCount = Shader.PropertyToID("_MotionJointCount");
        private static readonly int DataTextureSizeFaultyBricks = Shader.PropertyToID("_DataTextureSizeFaultyBricks");
        private static readonly int DataTextureSizeMotionJoints = Shader.PropertyToID("_DataTextureSizeMotionJoints");
        private static readonly int DataTextureSizeRectCutouts = Shader.PropertyToID("_DataTextureSizeRectCutouts");
        private static readonly int StartWallWithHalfBrick = Shader.PropertyToID("_StartWithHalfBrick");
        private static readonly int WallQuadScaleX = Shader.PropertyToID("_WallQuadScaleX");
        private static readonly int LeftInterlocked = Shader.PropertyToID("_IsLeftInterlocked");
        private static readonly int RightInterlocked = Shader.PropertyToID("_IsRightInterlocked");
        private static readonly int IsDesignClosingWall = Shader.PropertyToID("_IsDesignClosingWall");
        private static readonly int ShowDebugLengthColors = Shader.PropertyToID("_ShowDebugLengthColors");

        #endregion Shader Property ID Caches
        
        #endregion Fields & References

        internal void Initialize()
        {
            _wallFacadeManager = BrickWallFacadeManager.Instance;
            _interfaceManager = InterfaceManager.Instance;
            
            // Initialize wall data lists.
            WallData.rectCutouts = new List<RectCutout>();
            WallData.motionJoints = new List<MotionJoint>();
            WallData.referenceGridLinesHorizontal = new List<ReferenceGridLine>();
            WallData.referenceGridLinesVertical = new List<ReferenceGridLine>();
            WallData.leftPitchCutout = new PitchCutout {isLeftSideDirection = true};
            WallData.rightPitchCutout = new PitchCutout {isLeftSideDirection = false};
            
            InitializeMesh();
            
            _wallMaterial = new Material(_wallFacadeManager.wallMaterial);
            _meshRenderer = wallQuad.GetComponent<MeshRenderer>();
            _meshRenderer.material = _wallMaterial;

            faultyLayerRenderer.sharedMaterial.color = MainProgram.GlobalColors.faultyBrickColor;
            removedAreaLayerRenderer.sharedMaterial.color = MainProgram.GlobalColors.removedAreaColor;
            bottomBaseMortarRenderer.sharedMaterial.color = MainProgram.GlobalColors.mortarColor;
            
            InitializeShaderTextures();

            ToChangeToLengthMm = InitializedLengthMm = WallData.lengthMm;
            
            InitializeOriginSprite();
            
            UpdateFragmentShader();
            UpdateMortarAndSnapPositions();
        }

        private void OnDestroy()
        {
            if (_rectCutoutDataTexture != null) DestroyImmediate(_rectCutoutDataTexture);
            if (_motionJointDataTexture != null) DestroyImmediate(_motionJointDataTexture);

            if (_originSprite != null) Destroy(_originSprite);
        }

        internal void UpdateCompleteWallFacade()
        {
            UpdateMeshDimensions();
                
            TopViewDrawingLine.UpdateLength();
            
            HighlightedBrickId = -1;

            UpdateMortarAndSnapPositions();

            CheckIfLastSegmentHasCutBricks();
            
            _interfaceManager.bomView.RefreshBomData();

            UpdateExistingWallElements();
            
            UpdateFragmentShader();
        }

        private void UpdateExistingWallElements()
        {
            foreach (var rectCutout in UnityRectCutouts)
                rectCutout.UpdateVisualWallOrdering();
            
            foreach (var motionJoint in UnityMotionJoints)
                motionJoint.UpdateVisualWallOrdering();
            
            foreach (var refGridLineHorizontal in UnityReferenceGridLinesHorizontal)
                refGridLineHorizontal.UpdateVisualWallOrdering();
            
            foreach (var refGridLineVertical in UnityReferenceGridLinesVertical)
                refGridLineVertical.UpdateVisualWallOrdering();

            if (WallData.leftPitchCutout.isPlaced && UnityPitchCutoutLeft)
            {
                // When wall dimensions change (recalculate angle automatically)
                var (_, updatedPitchCutout) = UnityPitchCutout.ValidatePitchCutout(WallData.leftPitchCutout, this);
                WallData.leftPitchCutout = updatedPitchCutout;
            }

            if (WallData.rightPitchCutout.isPlaced && UnityPitchCutoutRight)
            {
                var (_, updatedPitchCutout) = UnityPitchCutout.ValidatePitchCutout(WallData.rightPitchCutout, this);
                WallData.rightPitchCutout = updatedPitchCutout;
            }
        }

        private void InitializeMesh()
        {
            var mesh = new Mesh();

            var height = MainProgram.MainParameters.wallHeightMm / 1000f;

            Vector3[] vertices =
            {
                new(0, 0, 0),
                new(WallData.lengthMeters, 0, 0),
                new(0, 0, height),
                new(WallData.lengthMeters, 0, height)
            };

            Vector2[] uvs =
            {
                new(0, 0), new(1, 0), new(0, 1), new(1, 1)
            };

            int[] triangles = {0, 2, 1, 2, 3, 1};

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();

            _meshFilter = wallQuad.GetComponent<MeshFilter>();
            if (_meshFilter == null)
                _meshFilter = gameObject.AddComponent<MeshFilter>();

            _meshFilter.mesh = mesh;

            if (wallQuad.GetComponent<MeshRenderer>() == null)
                gameObject.AddComponent<MeshRenderer>();

            UpdateMeshDimensions();
        }

        private void UpdateMeshDimensions()
        {
            var mesh = _meshFilter.mesh;
            var vertices = mesh.vertices;
            
            var height = MainProgram.MainParameters.wallHeightMm / 1000f;

            vertices[1] = new Vector3(WallData.lengthMeters, 0, 0);
            vertices[3] = new Vector3(WallData.lengthMeters, 0, height);
            vertices[2] = new Vector3(0, 0, height);

            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        internal void UpdateComponent()
        {
            IsLengthMmChanged = !MainProgram.IsFloatApproximatelyEqualTo(InitializedLengthMm, ToChangeToLengthMm);

            if (!IsLengthMmChanged)
            {
                Debug.Log("Nothing changed on wall length, aborting update.");
                return;
            }
            
            if (_wallFacadeManager != null)
            {
                var isTooShort = ToChangeToLengthMm < MainProgram.MainParameters.minWallLengthMm;
                var isTooLong = ToChangeToLengthMm > MainProgram.MainParameters.maxWallLengthMm;
                
                var (isValid, motionJointIndex, cutoutIndex) = InterfaceManager.IsWallDimensionChangeValid(this, ToChangeToLengthMm, MainProgram.MainParameters.wallHeightMm);

                // Proceed with wall dimension update
                if (isValid && !isTooShort && !isTooLong)
                    _wallFacadeManager.UpdateWallLength(this, ToChangeToLengthMm);
                else
                {
                    var message = isTooShort
                        ? string.Format(_interfaceManager.LocalizationData.inputWallSegmentLengthTooShortErrorMessage,
                            MainProgram.MainParameters.minWallLengthMm)
                        : string.Format(_interfaceManager.LocalizationData.inputWallSegmentLengthTooLongErrorMessage,
                            MainProgram.MainParameters.maxWallLengthMm);
                    
                    if (!isValid)
                    {
                        if (motionJointIndex >= 0)
                            message = string.Format(_interfaceManager.LocalizationData.wallSegmentInvalidUpdateMotionJointMessage, motionJointIndex + 1);
                        else if (cutoutIndex >= 0)
                            message = string.Format(_interfaceManager.LocalizationData.wallSegmentInvalidUpdateRectCutoutMessage, cutoutIndex + 1);
                    }
                    
                    User32.MessageBox
                    (
                        message,
                        _interfaceManager.LocalizationData.updateWallSegmentError,
                        User32.MessageBoxType.WARNING
                    );
            
                    IsLengthMmChanged = false;

                    ToChangeToLengthMm = 0;
                }
            
                HierarchyInspectorView.ClearInspectorEmptyGlobal();
            }
        }
        
        private void InitializeOriginSprite()
        {
            _originSprite = Instantiate(_interfaceManager.wallOriginPrefab, transform, true).transform;

            // Position at bottom-left corner
            _originSprite.position = transform.position;

            // Slight vertical offset to prevent Z-fighting with wall.
            _originSprite.localPosition = new Vector3(0, 0.0014f, 0);
        }

        private void InitializeShaderTextures()
        {
            _rectCutoutDataTexture = new Texture2D(_wallFacadeManager.rectCutoutsDataTextureSize, _wallFacadeManager.rectCutoutsDataTextureSize, TextureFormat.RGBAFloat, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            _motionJointDataTexture = new Texture2D(_wallFacadeManager.motionJointsDataTextureSize, _wallFacadeManager.motionJointsDataTextureSize, TextureFormat.RGBAFloat, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var emptyDataFaultyBricks = new Color[_wallFacadeManager.faultyBricksDataTextureSize * _wallFacadeManager.faultyBricksDataTextureSize];
            var emptyDataMotionJoints = new Color[_wallFacadeManager.motionJointsDataTextureSize * _wallFacadeManager.motionJointsDataTextureSize];
            var emptyDataRectCutouts = new Color[_wallFacadeManager.rectCutoutsDataTextureSize * _wallFacadeManager.rectCutoutsDataTextureSize];
            
            Array.Fill(emptyDataFaultyBricks, Color.clear);
            Array.Fill(emptyDataMotionJoints, Color.clear);
            Array.Fill(emptyDataRectCutouts, Color.clear);

            _rectCutoutDataTexture.SetPixels(emptyDataRectCutouts);
            _rectCutoutDataTexture.Apply(false);

            _motionJointDataTexture.SetPixels(emptyDataMotionJoints);
            _motionJointDataTexture.Apply(false);
            
            // Set initial shader parameters.
            _wallMaterial.SetColor(HighlightColor, MainProgram.GlobalColors.highlightBrickColor);
            _wallMaterial.SetFloat(MinimumBrickLength, MainProgram.MainParameters.minimumBrickLengthMm);
            _wallMaterial.SetFloat(MotionJointThickness, MainProgram.MainParameters.motionJointThicknessMm);
            
            _wallMaterial.SetColor(RectCutoutLLintelColor, MainProgram.GlobalColors.lTypeLintelVisualColor);
            _wallMaterial.SetColor(RectCutoutTLintelColor, MainProgram.GlobalColors.tTypeLintelVisualColor);
        }
        
        // Create cutout with vertical clamping and tracking
        internal void CreateRectCutout(Vector2 requestedBottomRightPosMm, Vector2 requestedSizeMm, RectCutout loadingFromData = default)
        {
            var isLoading = TopViewManager.IsLoadingDesignFromFile;
            
            RectCutout data = default;
            
            if (isLoading)
                data = loadingFromData;
            else
            {
                var clampedHeight = requestedSizeMm.y;// InterfaceManager.ClampRectCutoutHeightToBrickRows(requestedSizeMm.y);
            
                // Find nearest valid brick corner using calculated mortar pattern data.
                var validPosition = GetRectCutoutNearestStartOrHalfBrickPosition(requestedBottomRightPosMm, allRowBrickDataSets);

                int2 anchorBrickId = default;// GetBrickIdForPosition(position);

                if (validPosition != null)
                {
                    data = new RectCutout
                    {
                        userReqBottomRightPosMm = requestedBottomRightPosMm - new Vector2(MainProgram.MainParameters.mortarThicknessMm, 0),
                        finalBottomRightPosMm = new float2(validPosition.Value.x, validPosition.Value.y),
                        userReqSizeMm = requestedSizeMm,
                        finalClampedSizeMm = new float2(requestedSizeMm.x, clampedHeight),
                        anchorBrickId = anchorBrickId
                    };
                }
            }

            WallData.rectCutouts.Add(data);
            WallData.rectCutouts.Sort((a, b) => a.finalBottomRightPosMm.x.CompareTo(b.finalBottomRightPosMm.x));

            // Debug.Log($"Created tracked cutout at position {position} with clamped height {clampedHeight:F1}mm " +
            //           $"(requested {requestedHeight:F1}mm) anchored to brick {anchorBrickId}");
            
            var unityCutoutObj = Instantiate(_wallFacadeManager.unityRectCutoutPrefab, transform);
            MainProgram.GenerateUnityRectCutout(this, data, unityCutoutObj);
            
            _interfaceManager.SetInteractionMode(InteractionMode.None);
            
            _wallFacadeManager.UpdateAllWallsAndSnapPositions();
        }
        
        internal void CreatePitchCutout(bool isLeftSideDirection, float pitchAngleDeg, float heightOffsetFromGroundMm,
            float offsetFromWallCenterMm, PitchCutout loadingFromData = default)
        {
            // Check validity of loaded data based on pitch degree being at a realistic value.
            var isLoadingFromData = loadingFromData.pitchDegree > 1;
            
            PitchCutout data;

            if (isLoadingFromData)
            {
                data = loadingFromData;
                // print($"11 Use this loaded: levelHeightMm:{data.levelHeightMm}, pitchDegree: {data.pitchDegree}, centerOffsetMm: {data.centerOffsetMm}");
            }
            else
            {
                data = new PitchCutout
                {
                    isPlaced = true,
                    isLeftSideDirection = isLeftSideDirection,
                    centerOffsetMm = offsetFromWallCenterMm,
                    levelHeightMm = heightOffsetFromGroundMm,
                    pitchDegree = pitchAngleDeg,
                    pitchTanValue = Mathf.Tan(pitchAngleDeg * Mathf.Deg2Rad),
                    wallLocalTopCornerMeters = _interfaceManager.NewPitchCutoutWallLocalTopCornerMeters,
                    wallLocalCenterOffsetMm = _interfaceManager.NewPitchCutoutWallLocalCenterAnchorPosMm,
                    wallLocalLevelHeightMeters = _interfaceManager.NewPitchCutoutWallLocalLevelHeightMeters
                };
                
                // data = RecalculateNewPitchCutout(this, data, _interfaceManager.NewPitchCutoutWallLocalTopCornerMeters, _interfaceManager.NewPitchCutoutWallLocalCenterAnchorPosMm, _interfaceManager.NewPitchCutoutWallLocalLevelHeightMeters);
                
                // print($"22 Use this new: levelHeightMm:{data.levelHeightMm}, pitchDegree: {data.pitchDegree}, centerOffsetMm: {data.centerOffsetMm}");
            }

            if (isLeftSideDirection) WallData.leftPitchCutout = data;
            else WallData.rightPitchCutout = data;

            var unityPitchCutoutObj = Instantiate(_wallFacadeManager.unityPitchCutoutPrefab, transform);
            var unityPitchCutoutComponent = unityPitchCutoutObj.GetComponent<UnityPitchCutout>();
            
            MainProgram.GenerateUnityPitchCutout(this, data, unityPitchCutoutObj);
            
            // Debug.Log($"Created pitch cutout at {isLeftSideDirection ? "left half" : "right half"} of wall, with clamped height {clampedHeight:F1}mm " +
            //           $"(requested {requestedHeight:F1}mm) anchored to brick {anchorBrickId}");
            
            if (isLeftSideDirection) UnityPitchCutoutLeft = unityPitchCutoutComponent;
            else UnityPitchCutoutRight = unityPitchCutoutComponent;
            
            _interfaceManager.SetInteractionMode(InteractionMode.None);
            
            _wallFacadeManager.UpdateAllWallsAndSnapPositions();
        }

        // Create motion joint
        internal void CreateMotionJoint(Vector2 requestedPositionXMm, bool isPreciseMode, MotionJoint loadingFromData = default)
        {
            var isLoading = TopViewManager.IsLoadingDesignFromFile;
            
            MotionJoint data;

            if (isLoading)
                data = loadingFromData;
            else
            {
                var selectedThickness = GetMotionJointSnapGuideLineWidthMm(requestedPositionXMm.x, isPreciseMode);
                data = new MotionJoint
                {
                    xPositionMm = requestedPositionXMm.x,
                    thicknessMm = selectedThickness
                };
            }

            WallData.motionJoints.Add(data);
            WallData.motionJoints.Sort((a, b) => a.xPositionMm.CompareTo(b.xPositionMm));
            
            MainProgram.GenerateUnityMotionJoint(this, data);
            
            _interfaceManager.SetInteractionMode(InteractionMode.None);
            
            _wallFacadeManager.UpdateAllWallsAndSnapPositions();
            
            _interfaceManager.sideViewInput.RemoveMotionJointLooseInputField();
        }
        
        internal void CreateReferenceGridLine(ReferenceGridLine loadingFromData = default)
        {
            var isLoading = TopViewManager.IsLoadingDesignFromFile;
            
            ReferenceGridLine data;

            if (isLoading)
                data = loadingFromData;
            else
            {
                if (!HoveredReferenceGridLineData.HasValue) return;
            
                data = new ReferenceGridLine
                {
                    isHorizontal = HoveredReferenceGridLineData.Value.IsHorizontal,
                    positionMm = HoveredReferenceGridLineData.Value.PositionMm
                };
            }

            if (data.isHorizontal)
            {
                WallData.referenceGridLinesHorizontal.Add(data);
                WallData.referenceGridLinesHorizontal.Sort((a, b) => a.positionMm.y.CompareTo(b.positionMm.y));
            }
            else
            {
                WallData.referenceGridLinesVertical.Add(data);
                WallData.referenceGridLinesHorizontal.Sort((a, b) => a.positionMm.x.CompareTo(b.positionMm.x));
            }
            
            MainProgram.GenerateUnityReferenceGridLine(this, data);
            
            _interfaceManager.SetInteractionMode(InteractionMode.None);
            
            _wallFacadeManager.UpdateAllWallsAndSnapPositions();
        }
        
        internal void UpdateMotionJointByIndex(int index, float posXMm)
        {
            if (WallData.motionJoints.Count <= index || !WallData.motionJoints.Contains(WallData.motionJoints[index])) return;
            
            var joint = WallData.motionJoints[index];
            joint.xPositionMm = posXMm;
            WallData.motionJoints[index] = joint;
        }
        
        internal void UpdateRectCutoutByIndex(int index, RectCutout updatedData)
        {
            if (WallData.rectCutouts.Count <= index || !WallData.rectCutouts.Contains(WallData.rectCutouts[index])) return;
            
            WallData.rectCutouts[index] = updatedData;
        }
        
        internal void UpdatePitchCutout(PitchCutout updatedData)
        {
            if ((updatedData.isLeftSideDirection && !WallData.leftPitchCutout.isPlaced) || (!updatedData.isLeftSideDirection && !WallData.rightPitchCutout.isPlaced)) return;

            if (updatedData.isLeftSideDirection) WallData.leftPitchCutout = updatedData;
            else WallData.rightPitchCutout = updatedData;
        }
        
        internal void UpdateRefGridLineByIndex(int index, ReferenceGridLine updatedData)
        {
            var isHorizontal = updatedData.isHorizontal;
            var selectedList = isHorizontal ? ref WallData.referenceGridLinesHorizontal : ref WallData.referenceGridLinesVertical;
            
            if (selectedList.Count <= index || !selectedList.Contains(selectedList[index])) return;
            
            selectedList[index] = updatedData;
        }
        
        internal void DeleteMotionJointByIndex(int index)
        {
            if (index > WallData.motionJoints.Count - 1) return;
            
            var toDelete = UnityMotionJoints[index];
            
            // First delete the top view line.
            toDelete.DeleteTopViewLine();
            
            // Then delete the side view object too.
            Destroy(toDelete.gameObject);
            
            UnityMotionJoints.RemoveAt(index);
            WallData.motionJoints.RemoveAt(index);
        }
        
        internal void DeleteRectCutoutByIndex(int index)
        {
            if (index > WallData.rectCutouts.Count - 1) return;
            
            var toDelete = UnityRectCutouts[index];
            Destroy(toDelete.gameObject);
            
            UnityRectCutouts.RemoveAt(index);
            WallData.rectCutouts.RemoveAt(index);
        }
        
        internal void DeletePitchCutout(UnityPitchCutout pitchCutout, bool wasInitializedWasLeftDirection)
        {
            // If we're not changing direction for an existing element, but it doesn't seem to be placed in data, abort (Safety check).
            var isChangingDirectionForExisting = pitchCutout.Data.isLeftSideDirection != wasInitializedWasLeftDirection;
            
            if (!isChangingDirectionForExisting && pitchCutout.Data.isLeftSideDirection && !WallData.leftPitchCutout.isPlaced) return;
            if (!isChangingDirectionForExisting && !pitchCutout.Data.isLeftSideDirection && !WallData.rightPitchCutout.isPlaced) return;

            if (wasInitializedWasLeftDirection)
            {
                if (UnityPitchCutoutLeft)
                    Destroy(UnityPitchCutoutLeft.gameObject);
                
                WallData.leftPitchCutout = new PitchCutout {isLeftSideDirection = true};
            }
            else
            {
                if (UnityPitchCutoutRight)
                    Destroy(UnityPitchCutoutRight.gameObject);
                
                WallData.rightPitchCutout = new PitchCutout {isLeftSideDirection = false};
            }
        }
        
        internal void DeleteRefGridLineByIndex(int index, bool isHorizontal)
        {
            var selectedList = isHorizontal ? ref WallData.referenceGridLinesHorizontal : ref WallData.referenceGridLinesVertical;
            
            if (index > selectedList.Count - 1) return;
            
            var toDelete = isHorizontal ? UnityReferenceGridLinesHorizontal[index] : UnityReferenceGridLinesVertical[index];
            if (toDelete) Destroy(toDelete.gameObject);
            
            if (isHorizontal) UnityReferenceGridLinesHorizontal.RemoveAt(index);
            else UnityReferenceGridLinesVertical.RemoveAt(index);
            
            selectedList.RemoveAt(index);
        }

        internal void UpdateMortarAndSnapPositions()
        {
            CalculateWallBrickPositions(this, ref WallData, MainProgram.MainParameters, out allPartSegments, out allRowBrickDataSets);
            
            if (_wallFacadeManager.debugTestsManager.showCalculatedMortarPositions)
                InterfaceManager.DebugShowMortarSnapPositions(this);

            if (!_wallFacadeManager.debugTestsManager.hideFaultyBrickColors)
                UpdateFaultyAndRemovedAreaOverlays();

            UpdateBaseMortarLine();
        }
        
        // For motion joint snapping (quarter/half/three-quarter/end positions)
        // Restricts to snapping on full length bricks only.
        // Ignores wall start and end by two full length brick spaces.
        internal NearestMotionJointSnapData? GetNearestMotionJointSnapData(Vector2 position, bool isPreciseMode)
        {
            // Use loose positions.
            if (isPreciseMode)
            {
                // Precise position remains unchanged - no snapping
                if (position.x >= 0 && position.x <= WallData.lengthMm &&
                    position.y >= 0 && position.y <= MainProgram.MainParameters.wallHeightMm)
                {
                    // print($"wall:{gameObject.name}, pos: {position}");
                    return new NearestMotionJointSnapData(position.x, 0, MainProgram.MainParameters.motionJointThicknessMm);
                }
                return null;
            }

            // Else use snapped positions.
            var row = Mathf.FloorToInt(position.y / (MainProgram.MainParameters.brickHeightMm + MainProgram.MainParameters.mortarThicknessMm));
            
            if (row < allRowBrickDataSets.Length)
            {
                var snapDataList = new List<NearestMotionJointSnapData>();

                var bricks = allRowBrickDataSets.First(r => r.RowIndex == row).RowBricks;

                if (bricks.Count < 1)
                    return null;
                    
                // For motion joints: Add quarter, half, and three-quarter positions
                for (var i = 0; i < bricks.Count - 1; i++)
                {
                    // // Ignore snapping if in ignore zones.
                    // if (SnapPositionsIgnoreAreas(i, rowPositions, out var brickStart, out var brickEnd, out var brickLength)) 
                    //     continue;
                    
                    var brickEnd = bricks[i].PositionsXMm.y;

                    // Quarter, half, three-quarter positions
                    snapDataList.Add(new NearestMotionJointSnapData(bricks[i].SnapQuarterPosXMm, 0, MainProgram.MainParameters.motionJointThicknessMm));
                    snapDataList.Add(new NearestMotionJointSnapData(bricks[i].SnapHalfPosXMm, 0, MainProgram.MainParameters.mortarThicknessMm));
                    snapDataList.Add(new NearestMotionJointSnapData(bricks[i].SnapThreeFourthPosXMm, 0, MainProgram.MainParameters.motionJointThicknessMm));
                    snapDataList.Add(new NearestMotionJointSnapData(brickEnd, 0, MainProgram.MainParameters.mortarThicknessMm)); // Full position
                }
                
                var nearestSnapData = snapDataList.OrderBy(x => Mathf.Abs(x.NearestXPositionMm - position.x)).FirstOrDefault();
                return nearestSnapData;
            }
            return null;
        }

        internal void UpdateShaderBrickHighlight(Vector2 position)
        {
            int2 brickId = default;// GetBrickIdForPosition(position);
            HighlightedBrickId = brickId.x * 10000 + brickId.y;
        }

        internal float GetMotionJointSnapGuideLineWidthMm(float snappedOrLooseXPosMm, bool isPreciseMode)
        {
            var nominalThicknessMm = MainProgram.MainParameters.motionJointThicknessMm;
            
            // Initialize with either default motion joint thickness or snapped position data-based thickness.
            var width = HoveredMotionJointSnapData?.MotionJointWidthMm ?? nominalThicknessMm;
            
            // For Snap mode, check all conditions to select thickness.
            // Snap Width Rule 1: Motion joint on loose (non-ideal) position with No cut-bricks at an end segment ---> Width 5 mm.
            // Snap Width Rule 2: Motion joint on loose (non-ideal) position having cut-bricks at an end segment ---> Width 5 mm.
            // Snap Width Rule 3: Motion joint on ideal (start/quarter/half/three-quarter brick position over a mortar line) position having cut-bricks at an end segment ---> Width 5 mm.
            // Snap Width Rule 4: Motion joint on ideal (start/quarter/half/three-quarter brick position over a mortar line) position with No cut-bricks at an end segment ---> Width 10 mm.
            // Snap Width Rule 5: Motion joint on ¾ brick location (non-ideal position) with no cut-bricks at the end segment ---> Width 5 mm.
            // Snap Width Rule 6: Motion joint on ¾ brick location (non-ideal position) having cut-bricks at the end segment ---> Width 5 mm.
            if (!isPreciseMode)
            {
                // Check if we're beyond the right-most motion joint divided wall segment, if motion joints are present.
                // Check for cut bricks in the last wall segment if any motion joints exist.
                if (WallData.motionJoints is {Count: > 0})
                {
                    for (var i = 0; i < WallData.motionJoints.Count; i++)
                    {
                        var mJoint = WallData.motionJoints[i];
                        if (mJoint.xPositionMm < snappedOrLooseXPosMm)
                        {
                            // Our input x position crosses this joint's x position, check if we are after the final motion joint.
                            if (i > WallData.motionJoints.Count - 2)
                                return CheckWidthBasedOnLastSegmentCutBricks(width);
                        }
                    }
                }
                // Else check for cut bricks for entire wall length as the entire wall is treated as a segment.
                else
                    return CheckWidthBasedOnLastSegmentCutBricks(width);
            }
            // Else for Precise mode on, always use original thickness.
            else
                return nominalThicknessMm;
            
            // Else return initially calculated width based on snap positions.
            return width;

            float CheckWidthBasedOnLastSegmentCutBricks(float snapCalcWidth)
                => _isLastSegmentCutBricks ? nominalThicknessMm : snapCalcWidth;
        }
        
        private void CheckIfLastSegmentHasCutBricks()
        {
            var totalBrickWidth = MainProgram.MainParameters.wholeBrickLengthMm + MainProgram.MainParameters.mortarThicknessMm;
        
            // Find rightmost segment and get its length.
            var lastSegmentLength = allPartSegments.First(w => w.IsLastSegment).LengthMm;
        
            // Check grid alignment
            var n = (lastSegmentLength - MainProgram.MainParameters.wholeBrickLengthMm) / totalBrickWidth;
            var nFrac = n - Mathf.Floor(n);
        
            // Check for whole or half brick grid alignment
            var isWholeGridAligned = nFrac is < 0.01f or > 0.99f;
            var isHalfGridAligned = nFrac is > 0.49f and < 0.51f;
        
            _isLastSegmentCutBricks = !(isWholeGridAligned || isHalfGridAligned);
        }

        private void UpdateShaderCutoutTexture()
        {
            var rectCutoutData = new Color[_wallFacadeManager.rectCutoutsDataTextureSize * _wallFacadeManager.rectCutoutsDataTextureSize];
            Array.Fill(rectCutoutData, Color.clear);

            for (var i = 0; i < Mathf.Min(WallData.rectCutouts.Count, rectCutoutData.Length); i++)
            {
                var cutout = WallData.rectCutouts[i];
                rectCutoutData[i] = new Color(cutout.finalBottomRightPosMm.x, cutout.finalBottomRightPosMm.y, cutout.finalClampedSizeMm.x, cutout.finalClampedSizeMm.y);
            }

            _rectCutoutDataTexture.SetPixels(rectCutoutData);
            _rectCutoutDataTexture.Apply(false);
        }

        private void UpdateShaderMotionJointTexture()
        {
            var motionJointData = new Color[_wallFacadeManager.motionJointsDataTextureSize * _wallFacadeManager.motionJointsDataTextureSize];
            Array.Fill(motionJointData, Color.clear);

            for (var i = 0; i < Mathf.Min(WallData.motionJoints.Count, motionJointData.Length); i++)
            {
                var joint = WallData.motionJoints[i];
                motionJointData[i] = new Color(joint.xPositionMm, joint.thicknessMm, 0f, 0f);
            }

            _motionJointDataTexture.SetPixels(motionJointData);
            _motionJointDataTexture.Apply(false);
        }

        private void UpdateFaultyAndRemovedAreaOverlays()
        {
            // Update overlay mesh
            // Build mesh with faulty brick quads
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            
            var verticesRemovedArea = new List<Vector3>();
            var trianglesRemovedArea = new List<int>();
            var uvsRemovedArea = new List<Vector2>();
            
            var mortarThicknessMm = MainProgram.MainParameters.mortarThicknessMm;
            var rowHeightMm = MainProgram.MainParameters.brickHeightMm + mortarThicknessMm;
            
            var wallStartsWithHalf = WallData.isRow0StartWithHalfBrick;
            var distanceToNotRenderMm = (MainProgram.MainParameters.wholeBrickLengthMm - mortarThicknessMm) / 2f;
            
            var wallShouldEndWithHalf = ShouldWallRow0EndWithHalfBrick(
                WallData.isDesignClosingWall,
                WallData.isRow0StartWithHalfBrick,
                MainProgram.MainParameters.wholeBrickLengthMm,
                mortarThicknessMm,
                WallData.lengthMm);
            
            // FAULTY BRICKS - MANY PER ROW.
            foreach (var rowData in allRowBrickDataSets)
            {
                if (rowData.RowBricks == null) continue;
                
                foreach (var brick in rowData.RowBricks)
                {
                    if (brick.IsFaulty)
                    {
                        var x = brick.PositionsXMm.x / 1000f;
                        var z = (brick.RowIndex * rowHeightMm + mortarThicknessMm) / 1000f;
                        var w = brick.LengthMm / 1000f;
                        var h = MainProgram.MainParameters.brickHeightMm / 1000f;
                    
                        var vi = vertices.Count;
                    
                        // Add quad vertices (slightly above wall to avoid z-fighting)
                        vertices.Add(new Vector3(x, 0.001f, z));
                        vertices.Add(new Vector3(x + w, 0.001f, z));
                        vertices.Add(new Vector3(x, 0.001f, z + h));
                        vertices.Add(new Vector3(x + w, 0.001f, z + h));
                    
                        uvs.Add(Vector2.zero);
                        uvs.Add(Vector2.right);
                        uvs.Add(Vector2.up);
                        uvs.Add(Vector2.one);
                    
                        // Add two triangles
                        triangles.Add(vi);
                        triangles.Add(vi + 2);
                        triangles.Add(vi + 1);
                    
                        triangles.Add(vi + 1);
                        triangles.Add(vi + 2);
                        triangles.Add(vi + 3);
                    }
                }
            }
            
            // EDGE BRICKS - ONCE PER ROW.
            for (var row = 0; row < allRowBrickDataSets.Length; row++)
            {
                var isStartOffsetRow = row % 2 == 1;
                var z = (row * rowHeightMm + mortarThicknessMm - (row == 0 ? mortarThicknessMm : 0)) / 1000f;
                var h = (rowHeightMm + (row == 0 ? mortarThicknessMm : 0)) / 1000f;
                
                // Left edge
                if (!IsLeftOpen)
                {
                    var thisRowStartsWithHalf = wallStartsWithHalf ? !isStartOffsetRow : isStartOffsetRow;
                    
                    if ((wallStartsWithHalf && thisRowStartsWithHalf) || (!wallStartsWithHalf && thisRowStartsWithHalf))
                    {
                        var vi = verticesRemovedArea.Count;
                        verticesRemovedArea.Add(new Vector3(0, 0.001f, z));
                        verticesRemovedArea.Add(new Vector3(distanceToNotRenderMm / 1000f, 0.001f, z));
                        verticesRemovedArea.Add(new Vector3(0, 0.001f, z + h));
                        verticesRemovedArea.Add(new Vector3(distanceToNotRenderMm / 1000f, 0.001f, z + h));
                    
                        uvsRemovedArea.Add(Vector2.zero);
                        uvsRemovedArea.Add(Vector2.zero);
                        uvsRemovedArea.Add(Vector2.zero);
                        uvsRemovedArea.Add(Vector2.zero);
                    
                        trianglesRemovedArea.Add(vi);
                        trianglesRemovedArea.Add(vi + 2);
                        trianglesRemovedArea.Add(vi + 1);
                        trianglesRemovedArea.Add(vi + 1);
                        trianglesRemovedArea.Add(vi + 2);
                        trianglesRemovedArea.Add(vi + 3);
                    }
                }
                
                // Right edge
                if (!IsRightOpen)
                {
                    var thisRowEndsWithHalf = wallShouldEndWithHalf ? !isStartOffsetRow : isStartOffsetRow;
                    
                    if ((!wallShouldEndWithHalf && thisRowEndsWithHalf) || (wallShouldEndWithHalf && thisRowEndsWithHalf))
                    {
                        var x = (WallData.lengthMm - distanceToNotRenderMm) / 1000f;
                        var w = distanceToNotRenderMm / 1000f;
                    
                        var vi = verticesRemovedArea.Count;
                        verticesRemovedArea.Add(new Vector3(x, 0.001f, z));
                        verticesRemovedArea.Add(new Vector3(x + w, 0.001f, z));
                        verticesRemovedArea.Add(new Vector3(x, 0.001f, z + h));
                        verticesRemovedArea.Add(new Vector3(x + w, 0.001f, z + h));
                    
                        uvsRemovedArea.Add(Vector2.zero);
                        uvsRemovedArea.Add(Vector2.zero);
                        uvsRemovedArea.Add(Vector2.zero);
                        uvsRemovedArea.Add(Vector2.zero);
                    
                        trianglesRemovedArea.Add(vi);
                        trianglesRemovedArea.Add(vi + 2);
                        trianglesRemovedArea.Add(vi + 1);
                        trianglesRemovedArea.Add(vi + 1);
                        trianglesRemovedArea.Add(vi + 2);
                        trianglesRemovedArea.Add(vi + 3);
                    }
                }
            }
            
            // Add motion joint quads (full height)
            foreach (var joint in WallData.motionJoints)
            {
                var x = joint.xPositionMm / 1000f;
                var halfThickness = joint.thicknessMm / 2000f;
                var wallHeightM = MainProgram.MainParameters.wallHeightMm / 1000f;
                
                var vi = verticesRemovedArea.Count;
                
                verticesRemovedArea.Add(new Vector3(x - halfThickness, 0.002f, 0));
                verticesRemovedArea.Add(new Vector3(x + halfThickness, 0.002f, 0));
                verticesRemovedArea.Add(new Vector3(x - halfThickness, 0.002f, wallHeightM));
                verticesRemovedArea.Add(new Vector3(x + halfThickness, 0.002f, wallHeightM));
                
                uvsRemovedArea.Add(Vector2.zero);
                uvsRemovedArea.Add(Vector2.zero);
                uvsRemovedArea.Add(Vector2.zero);
                uvsRemovedArea.Add(Vector2.zero);
                
                trianglesRemovedArea.Add(vi);
                trianglesRemovedArea.Add(vi + 2);
                trianglesRemovedArea.Add(vi + 1);
                trianglesRemovedArea.Add(vi + 1);
                trianglesRemovedArea.Add(vi + 2);
                trianglesRemovedArea.Add(vi + 3);
            }
            
            // Add rect cutout quads
            foreach (var cutout in WallData.rectCutouts)
            {
                var x = (cutout.finalBottomRightPosMm.x - cutout.finalClampedSizeMm.x) / 1000f;
                var y = (cutout.finalBottomRightPosMm.y + mortarThicknessMm) / 1000f;
                var w = cutout.finalClampedSizeMm.x / 1000f;
                var h = cutout.finalClampedSizeMm.y / 1000f;
                
                var vi = verticesRemovedArea.Count;
                
                verticesRemovedArea.Add(new Vector3(x, 0.002f, y));
                verticesRemovedArea.Add(new Vector3(x + w, 0.002f, y));
                verticesRemovedArea.Add(new Vector3(x, 0.002f, y + h));
                verticesRemovedArea.Add(new Vector3(x + w, 0.002f, y + h));
                
                uvsRemovedArea.Add(Vector2.zero);
                uvsRemovedArea.Add(Vector2.zero);
                uvsRemovedArea.Add(Vector2.zero);
                uvsRemovedArea.Add(Vector2.zero);
                
                trianglesRemovedArea.Add(vi);
                trianglesRemovedArea.Add(vi + 2);
                trianglesRemovedArea.Add(vi + 1);
                trianglesRemovedArea.Add(vi + 1);
                trianglesRemovedArea.Add(vi + 2);
                trianglesRemovedArea.Add(vi + 3);
            }
            
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateBounds();
            
            var meshRemovedArea = new Mesh();
            meshRemovedArea.SetVertices(verticesRemovedArea);
            meshRemovedArea.SetTriangles(trianglesRemovedArea, 0);
            meshRemovedArea.SetUVs(0, uvsRemovedArea);
            meshRemovedArea.RecalculateBounds();
            
            faultyLayerMeshFilter.mesh = mesh;
            removedAreaLayerMeshFilter.mesh = meshRemovedArea;
            
            // Debug.Log($"Faulty brick overlay: {vertices.Count / 4} quads, {vertices.Count} vertices");
        }

        private void UpdateBaseMortarLine()
        {
            var baseMortarTransform = bottomBaseMortarRenderer.transform;

            var halfBrickThicknessMm = MainProgram.MainParameters.HalfBrickLengthMm;
            var mortarThicknessMm = MainProgram.MainParameters.mortarThicknessMm;

            var leftOffsetMeters = WallData.isRow0StartWithHalfBrick ? halfBrickThicknessMm / 1000f : 0;
            var rightOffsetMeters = 0f;

            if (!IsRightOpen)
            {
                var shouldWallRow0EndHalfBrick = ShouldWallRow0EndWithHalfBrick(WallData.isDesignClosingWall, WallData.isRow0StartWithHalfBrick,
                    MainProgram.MainParameters.wholeBrickLengthMm, mortarThicknessMm, WallData.lengthMm);
                
                rightOffsetMeters = shouldWallRow0EndHalfBrick ? halfBrickThicknessMm / 1000f : 0;
            }

            baseMortarTransform.position = transform.position + new Vector3(WallData.lengthMm / 2000f + (leftOffsetMeters - rightOffsetMeters)/2f, 0.1f, mortarThicknessMm / 2000f);
            baseMortarTransform.localScale = new Vector3(WallData.lengthMeters - leftOffsetMeters - rightOffsetMeters, mortarThicknessMm / 1000f, 1);
        }

        private void UpdateFragmentShader()
        {
            if (_wallMaterial == null) 
                return;
            
            UpdateShaderCutoutTexture();
            UpdateShaderMotionJointTexture();
            
            // Get object scale and pass to shader
            var scale = wallQuad.localScale;
            _wallMaterial.SetFloat(WallQuadScaleX, scale.x);

            _wallMaterial.SetColor(BrickColor, MainProgram.GlobalColors.brickBaseColor);
            _wallMaterial.SetColor(MortarColor, MainProgram.GlobalColors.mortarColor);
            _wallMaterial.SetFloat(BrickLength, MainProgram.MainParameters.wholeBrickLengthMm);
            _wallMaterial.SetFloat(BrickHeight, MainProgram.MainParameters.brickHeightMm);
            _wallMaterial.SetFloat(MortarThickness, MainProgram.MainParameters.mortarThicknessMm);
            
            _wallMaterial.SetFloat(WallLength, WallData.lengthMm);
            _wallMaterial.SetFloat(WallHeight, MainProgram.MainParameters.wallHeightMm);
            
            _wallMaterial.SetFloat(HighlightBrickId, HighlightedBrickId);
            
            _wallMaterial.SetInt(HasLeftPitchCutout, WallData.leftPitchCutout.isPlaced ? 1 : 0);
            _wallMaterial.SetFloat(LeftPitchCutoutPitchTan, WallData.leftPitchCutout.pitchTanValue);
            _wallMaterial.SetVector(LeftPitchCutoutWallTopCornerPointMeters, new float4(WallData.leftPitchCutout.wallLocalTopCornerMeters.xy, Vector2.zero));
            _wallMaterial.SetVector(LeftPitchCutoutWallCenterOffsetPointMm, new float4(WallData.leftPitchCutout.wallLocalCenterOffsetMm.xy, Vector2.zero));
            _wallMaterial.SetFloat(LeftPitchCutoutWallLevelHeightPointMeters, WallData.leftPitchCutout.wallLocalLevelHeightMeters);
            
            _wallMaterial.SetInt(HasRightPitchCutout, WallData.rightPitchCutout.isPlaced ? 1 : 0);
            _wallMaterial.SetFloat(RightPitchCutoutPitchTan, WallData.rightPitchCutout.pitchTanValue);
            _wallMaterial.SetVector(RightPitchCutoutWallTopCornerPointMeters, new float4(WallData.rightPitchCutout.wallLocalTopCornerMeters.xy, Vector2.zero));
            _wallMaterial.SetVector(RightPitchCutoutWallCenterOffsetPointMm, new float4(WallData.rightPitchCutout.wallLocalCenterOffsetMm.xy, Vector2.zero));
            _wallMaterial.SetFloat(RightPitchCutoutWallLevelHeightPointMeters, WallData.rightPitchCutout.wallLocalLevelHeightMeters);
            
            _wallMaterial.SetInt(LeftInterlocked, IsLeftOpen ? 0 : 1);
            _wallMaterial.SetInt(RightInterlocked, IsRightOpen ? 0 : 1);
            
            _wallMaterial.SetInt(IsDesignClosingWall, WallData.isDesignClosingWall ? 1 : 0);
            
            _wallMaterial.SetInt(StartWallWithHalfBrick, WallData.isRow0StartWithHalfBrick ? 1 : 0);

            _wallMaterial.SetTexture(RectCutoutDataTexture, _rectCutoutDataTexture);
            _wallMaterial.SetInt(RectCutoutCount, WallData.rectCutouts?.Count ?? 0);

            _wallMaterial.SetTexture(MotionJointDataTexture, _motionJointDataTexture);
            _wallMaterial.SetInt(MotionJointCount, WallData.motionJoints?.Count ?? 0);

            _wallMaterial.SetInt(DataTextureSizeFaultyBricks, _wallFacadeManager.faultyBricksDataTextureSize);
            _wallMaterial.SetInt(DataTextureSizeMotionJoints, _wallFacadeManager.motionJointsDataTextureSize);
            _wallMaterial.SetInt(DataTextureSizeRectCutouts, _wallFacadeManager.rectCutoutsDataTextureSize);
        }

        internal void ClearAll()
        {
            WallData.rectCutouts.Clear();
            WallData.motionJoints.Clear();
        }

        internal void VisualizeBrickLengths(bool enable)
        {
            if (_wallMaterial == null) return;
            _wallMaterial.SetInt(ShowDebugLengthColors, enable ? 1 : 0);
        }
    }
}