using AURA.Profile.Api;
using Xunit;

namespace AURA.M1.RegressionTests;

public sealed class DoctorNameSearchTests
{
    [M1PostgresFact]
    public async Task Search_matches_names_before_worklist_paging_without_exposing_other_assignments()
    {
        await using var db=await Database.CreateAsync();
        var admin=Guid.NewGuid();var doctor=Guid.NewGuid();var other=Guid.NewGuid();
        var repo=new ProfileRepository(db.Profile,new Accounts());
        var clinic=await repo.RegisterClinicAsync(admin,new("SYNTHETIC name search",null,null,null,null));
        await db.SqlAsync("UPDATE profile.clinics SET status='ACTIVE' WHERE clinic_id=$1",clinic.ClinicId);
        await db.SqlAsync("INSERT INTO profile.memberships(clinic_id,account_id,role,status) VALUES($1,$2,'DOCTOR','ACTIVE'),($1,$3,'DOCTOR','ACTIVE')",clinic.ClinicId,doctor,other);
        var hoa=Guid.NewGuid();var an=Guid.NewGuid();var hidden=Guid.NewGuid();
        foreach(var (id,name,assigned) in new[] {(hoa,"Nguyễn Hoa",doctor),(an,"Trần An",doctor),(hidden,"Nguyễn Hoa",other)})
        {
            await db.SqlAsync("INSERT INTO profile.patients(patient_id,tenant_id,owner_principal_id,full_name) VALUES($1,$2,$3,$4)",id,clinic.TenantId,clinic.ClinicId,name);
            await db.SqlAsync("INSERT INTO profile.doctor_assignments(clinic_id,doctor_account_id,patient_id) VALUES($1,$2,$3)",clinic.ClinicId,assigned,id);
        }
        var found=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],null,null,"ACTIVE",default,"hoa");
        Assert.True(found.Success);Assert.Equal(hoa,Assert.Single(found.Items!).PatientId);
        var all=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],null,null,"ACTIVE");
        Assert.Equal(2,all.Items!.Count);
        var first=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],null,null,"ACTIVE",default,null,1,0);
        var second=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],null,null,"ACTIVE",default,null,1,1);
        Assert.NotEqual(Assert.Single(first.Items!).PatientId,Assert.Single(second.Items!).PatientId);
        var literal=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],null,null,"ACTIVE",default,"%");
        Assert.Empty(literal.Items!);
        var denied=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],other,null,"ACTIVE",default,"Hoa");
        Assert.False(denied.Success);
        await db.SqlAsync("UPDATE profile.memberships SET status='REVOKED' WHERE clinic_id=$1 AND account_id=$2",clinic.ClinicId,doctor);
        var revoked=await repo.GetDoctorAssignmentsAsync(clinic.ClinicId,doctor,["DOCTOR"],null,null,"ACTIVE",default,"Hoa");
        Assert.False(revoked.Success);
    }

    private sealed class Accounts:IAccountAuthority
    {
        public Task<AccountAuthoritySnapshot?> GetAsync(Guid id,CancellationToken ct) =>
            Task.FromResult<AccountAuthoritySnapshot?>(new(id,"ACTIVE",["DOCTOR"]));
    }
}
