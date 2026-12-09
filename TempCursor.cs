namespace WizardOfOz.Witch.Engine
{
    interface TempCursor
    {
        void SetPositionTo(DataAccess.DataProviderRow row);
        void SetPositionTo(DataAccess.DataProviderRow row, bool clearCache);
        bool MoveNext();
    }
}
