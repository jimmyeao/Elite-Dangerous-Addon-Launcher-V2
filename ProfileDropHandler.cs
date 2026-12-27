using GongSolutions.Wpf.DragDrop;
using System.Windows;

namespace Elite_Dangerous_Addon_Launcher_V2
{
    public class ProfileDropHandler : IDropTarget
    {
        #region Private Fields

        private Profile _profile;

        #endregion Private Fields

        #region Public Constructors

        public ProfileDropHandler(Profile profile)
        {
            _profile = profile;
        }

        #endregion Public Constructors

        #region Public Methods

        public void DragOver(IDropInfo dropInfo)
        {
            var sourceItem = dropInfo.Data as MyApp;

            if (sourceItem != null && _profile.Apps.Contains(sourceItem))
            {
                dropInfo.DropTargetAdorner = DropTargetAdorners.Insert;
                dropInfo.Effects = DragDropEffects.Move;
            }
        }

        public void Drop(IDropInfo dropInfo)
        {
            var sourceItem = dropInfo.Data as MyApp;
            int sourceIndex = sourceItem == null ? -1 : _profile.Apps.IndexOf(sourceItem);
            if (sourceIndex < 0)
                return;

            // InsertIndex is the gap the user dropped into, counted before the item is lifted out.
            int targetIndex = dropInfo.InsertIndex > sourceIndex ? dropInfo.InsertIndex - 1 : dropInfo.InsertIndex;
            targetIndex = System.Math.Clamp(targetIndex, 0, _profile.Apps.Count - 1);

            // The ViewModel renumbers and saves whenever the collection changes.
            if (targetIndex != sourceIndex)
                _profile.Apps.Move(sourceIndex, targetIndex);
        }

        #endregion Public Methods
    }
}