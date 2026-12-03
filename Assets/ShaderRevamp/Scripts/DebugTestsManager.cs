using System.Collections;
using ShaderRevamp.Scripts.Frontend.TopView;
using UnityEngine;

using static ShaderRevamp.Scripts.DataStructures;

namespace ShaderRevamp.Scripts
{
    /// <summary>
    /// Test class to quickly load saved designs to test implementation.
    /// Also lets auto-creation of first wall.
    /// </summary>
    public class DebugTestsManager : MonoBehaviour
    {
        [Header("Auto load test design")]
        [SerializeField] private bool isAutoLoadTestDesign;
        [SerializeField] private string testDesignPath;
        
        [Header("Auto creation / Debug first wall")]
        [SerializeField] private bool isAutoCreateFirstWall;
        [SerializeField] private float autoCreateFirstWallLengthMm = 2000;
        
        [Header("Auto switch to side view")]
        [SerializeField] private bool isAutoSwitchToSideView;
        
        [Header("Debug Visual Settings")] 
        [SerializeField] internal bool showCalculatedMortarPositions;
        [SerializeField] internal bool showBrickLengthsForAll;
        [SerializeField] internal bool hideFaultyBrickColors;
        
        [Header("References")]
        [SerializeField] private TopView topView;
        
        private MainProgram _mainProgram;
        private TopViewManager _topViewManager;
        private BrickWallFacadeManager _wallFacadeManager;
        private TopViewInput _topViewInput;

        private void Awake()
        {
            _mainProgram = GetComponent<MainProgram>();
            _topViewManager = GetComponent<TopViewManager>();
            _wallFacadeManager = GetComponent<BrickWallFacadeManager>();
            _topViewInput = GetComponent<TopViewInput>();
        }

        private void Start()
        {
            if (isAutoSwitchToSideView)
                StartCoroutine(AutoSwitchToSideView());
            
            if (isAutoCreateFirstWall)
                StartCoroutine(AutoCreateFirstWallCoroutine());
            
            if (isAutoLoadTestDesign)
                StartCoroutine(AutoLoadTestDesignCoroutine());
        }

        private IEnumerator AutoSwitchToSideView()
        {
            yield return new WaitForSeconds(0.3f);
            topView.ResultClicked(null);
        }
        
        private IEnumerator AutoCreateFirstWallCoroutine()
        {
            yield return new WaitForSeconds(0.2f);
            
            var meters = autoCreateFirstWallLengthMm / 1000f;
            
            var increment = TopViewManager.MetersToBrickIncrements(meters);
            var roundIncrement = Mathf.RoundToInt(increment);

            var above = TopViewManager.BrickIncrementsToMeters(roundIncrement - 1);
            var under = TopViewManager.BrickIncrementsToMeters(roundIncrement + 1);

            above = Mathf.Abs(autoCreateFirstWallLengthMm - above);
            under = Mathf.Abs(autoCreateFirstWallLengthMm - under);

            var nearestRounded = above < under ? roundIncrement - 1 : roundIncrement + 1;

            meters = TopViewManager.NumberOfThreeQuarterLengthBricks(roundIncrement) > 0 ?
                TopViewManager.BrickIncrementsToMeters(nearestRounded) :
                TopViewManager.BrickIncrementsToMeters(roundIncrement);
            
            var newWall = _topViewManager.GenerateWallSegment(new Vector3(-1.8f, 0, -0.8f), Direction.East,
                true, meters, false);
            
            newWall.TopViewDrawingLine.UpdatePositionRotationByConnected();
            _topViewInput.UpdateGuidanceAndOpenEndLines();
            _wallFacadeManager.UpdateAllWallsAndSnapPositions();
        }
        
        private IEnumerator AutoLoadTestDesignCoroutine()
        {
            yield return new WaitForSeconds(0.5f);
            
            // try
            {
                _mainProgram.LoadAndGenerateDesign(testDesignPath);
            }
            // catch (Exception e)
            // {
            //     Debug.LogError($"Error while auto-loading test design: {e.Message}");
            // }
        }
    }
}