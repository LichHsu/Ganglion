using System.Reflection;
using Ganglion.Equipment;

namespace Ganglion.Runtime.Tests;

public sealed class EquipmentSemanticContractTests
{
    [Fact]
    public void M21A_EquipmentAssemblyHasNoGanglionProjectDependencies()
    {
        var references =
            typeof(EquipmentDefinition)
                .Assembly
                .GetReferencedAssemblies()
                .Select(static reference =>
                    reference.Name)
                .Where(static name =>
                    name is not null &&
                    name.StartsWith(
                        "Ganglion.",
                        StringComparison.Ordinal))
                .ToArray();

        Assert.Empty(references);
    }

    [Fact]
    public void M21B_RuntimeAssemblyDoesNotReferenceEquipment()
    {
        var references =
            typeof(ReferenceRuntime)
                .Assembly
                .GetReferencedAssemblies()
                .Select(static reference =>
                    reference.Name)
                .ToArray();

        Assert.DoesNotContain(
            "Ganglion.Equipment",
            references);
    }

    [Fact]
    public void M21E_TypedEquipmentIdentitiesRemainDistinct()
    {
        var role =
            new EquipmentRoleId(
                "TransferCell::Axis");

        var observation =
            new ObservationId(
                "TransferCell::Axis");

        var operation =
            new OperationId(
                "TransferCell::Axis");

        Assert.Equal(
            "TransferCell::Axis",
            role.Value);
        Assert.Equal(
            "TransferCell::Axis",
            observation.Value);
        Assert.Equal(
            "TransferCell::Axis",
            operation.Value);

        Assert.Equal(
            EquipmentSubjectKind.Role,
            EquipmentSubjectRef.From(role).Kind);
        Assert.Equal(
            EquipmentSubjectKind.Observation,
            EquipmentSubjectRef.From(observation).Kind);
        Assert.Equal(
            EquipmentSubjectKind.Operation,
            EquipmentSubjectRef.From(operation).Kind);
    }

    [Fact]
    public void M21E_EquipmentDefinitionCopiesInputCollections()
    {
        var roles =
            new List<EquipmentRole>
            {
                new(
                    new EquipmentRoleId(
                        "TransferCell::Axis")),
            };

        var definition =
            new EquipmentDefinition(
                "TransferCell",
                roles,
                [],
                [],
                [],
                []);

        roles.Clear();

        Assert.Single(
            definition.Roles);
        Assert.Equal(
            "TransferCell::Axis",
            definition.Roles[0].Id.Value);
    }

    [Fact]
    public void M21F_RelationsUseExplicitTypedSubjectReferences()
    {
        var roleId =
            new EquipmentRoleId(
                "TransferCell::Axis");
        var operationId =
            new OperationId(
                "TransferCell::Move");

        var relation =
            new EquipmentRelation(
                EquipmentSubjectRef.From(
                    operationId),
                EquipmentRelationKind.Targets,
                EquipmentSubjectRef.From(
                    roleId));

        Assert.Equal(
            EquipmentSubjectKind.Operation,
            relation.Source.Kind);
        Assert.Equal(
            EquipmentRelationKind.Targets,
            relation.Kind);
        Assert.Equal(
            EquipmentSubjectKind.Role,
            relation.Target.Kind);
    }

    [Fact]
    public void M21T_OperationInvocationIdentityUsesOperationAndRootSpike()
    {
        var operationId =
            new OperationId(
                "TransferCell::Move");

        var first =
            OperationInvocationId.FromRootSpike(
                operationId,
                17);
        var repeated =
            OperationInvocationId.FromRootSpike(
                operationId,
                17);
        var next =
            OperationInvocationId.FromRootSpike(
                operationId,
                18);

        Assert.Equal(
            "TransferCell::Move@00000000000000000017",
            first.Value);
        Assert.Equal(
            first,
            repeated);
        Assert.NotEqual(
            first,
            next);
    }

    [Fact]
    public void OperationInvocationIdentityRejectsInvalidInputs()
    {
        Assert.Throws<ArgumentException>(
            () =>
                OperationInvocationId.FromRootSpike(
                    new OperationId(string.Empty),
                    1));

        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                OperationInvocationId.FromRootSpike(
                    new OperationId(
                        "TransferCell::Move"),
                    0));
    }
}
