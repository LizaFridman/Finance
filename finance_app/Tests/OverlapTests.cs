using Household.Storage;
using System.Security.Cryptography;
using Xunit;

public class OverlapTests
{
    [Fact]
    public void ReopenAndLinkEvidenceWithoutReplacingDecisions()
    {
        var dir=Directory.CreateTempSubdirectory("household-overlap");
        string file=Path.Combine(dir.FullName,"test.db");
        var key=RandomNumberGenerator.GetBytes(32);
        var source=Guid.NewGuid();
        var export=SHA256.HashData("synthetic month"u8);
        var annual=SHA256.HashData("synthetic annual"u8);
        var first=new EvidenceRow(1,5,new(2026,3,2),-1450);
        var second=first with {Row=6};
        Guid id;
        using(var db=new Vault(file,key))
        {
            var ids=db.ConfirmImport(source,export,[first,second]);
            id=ids[0];
            Assert.NotEqual(id,ids[1]);
            db.Save(id.ToString(),"shared");
        }
        using(var db=new Vault(file,key,true))
        {
            Assert.Equal(id,db.ConfirmImport(source,export,[first,second])[0]);
            Assert.Throws<InvalidOperationException>(()=>db.ConfirmImport(source,export,[first]));
            var another=new EvidenceRow(1,7,new(2026,3,3),-650);
            Assert.Throws<InvalidOperationException>(()=>db.ConfirmImport(source,annual,[another,first]));
            Assert.Empty(db.Candidates(source,another));
            var linked=first with {LinkTo=id};
            var ids=db.ConfirmImport(source,annual,[another,linked,second with {ConfirmDistinct=true}]);
            Assert.Equal(id,ids[1]);
            Assert.Equal(3,db.Candidates(source,first).Count);
            Assert.Equal("shared",db.Load(id.ToString()));
            Assert.Equal(ids,db.ConfirmImport(source,annual,[another,first,second]));
            var other=Guid.NewGuid();
            Assert.Empty(db.Candidates(other,first));
            Assert.Throws<InvalidOperationException>(()=>db.ConfirmImport(other,export,[linked]));
            Assert.NotEqual(id,db.ConfirmImport(other,export,[first])[0]);
        }
        File.Delete(file);
        dir.Delete();
    }
}
