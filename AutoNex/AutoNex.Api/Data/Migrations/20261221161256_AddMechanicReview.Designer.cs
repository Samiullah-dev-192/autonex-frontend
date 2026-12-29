using System;
using AutoNex.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace AutoNex.Api.Data.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261221161256_AddMechanicReview")]
    partial class AddMechanicReview
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder.HasAnnotation("ProductVersion", "8.0.34");

            modelBuilder.Entity("AutoNex.Api.Models.Mechanic", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("TEXT");

                    b.Property<bool>("IsActive")
                        .HasColumnType("INTEGER");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("Specialty")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.ToTable("Mechanics");
                });

            modelBuilder.Entity("AutoNex.Api.Models.RepairHistory", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("TEXT");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("TEXT");

                    b.Property<string>("Message")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<Guid>("RepairJobId")
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.HasIndex("RepairJobId");

                    b.ToTable("RepairHistories");
                });

            modelBuilder.Entity("AutoNex.Api.Models.RepairJob", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("TEXT");

                    b.Property<string>("ApprovalStatus")
                        .HasColumnType("TEXT");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("TEXT");

                    b.Property<Guid>("CustomerId")
                        .HasColumnType("TEXT");

                    b.Property<decimal>("Estimate")
                        .HasColumnType("TEXT");

                    b.Property<DateTime?>("EstimatedCompletion")
                        .HasColumnType("TEXT");

                    b.Property<decimal?>("ExtraWorkAmount")
                        .HasColumnType("TEXT");

                    b.Property<string>("ExtraWorkDescription")
                        .HasColumnType("TEXT");

                    b.Property<string>("ExtraWorkNote")
                        .HasColumnType("TEXT");

                    b.Property<decimal>("FinalCost")
                        .HasColumnType("TEXT");

                    b.Property<bool>("IsPriority")
                        .HasColumnType("INTEGER");

                    b.Property<Guid?>("MechanicId")
                        .HasColumnType("TEXT");

                    b.Property<string>("PartsJson")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<int>("ProgressStage")
                        .HasColumnType("INTEGER");

                    b.Property<string>("Service")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<DateTime>("ServiceDate")
                        .HasColumnType("TEXT");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<int>("TotalStages")
                        .HasColumnType("INTEGER");

                    b.Property<DateTime>("UpdatedAt")
                        .HasColumnType("TEXT");

                    b.Property<string>("VehicleMake")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("VehicleModel")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("VehicleRegistration")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("VehicleYear")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.HasIndex("CustomerId");

                    b.HasIndex("MechanicId");

                    b.HasIndex("Status", "IsPriority", "CreatedAt");

                    b.ToTable("RepairJobs");
                });

            modelBuilder.Entity("AutoNex.Api.Models.Review", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("TEXT");

                    b.Property<string>("Comment")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("TEXT");

                    b.Property<string>("MechanicComment")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<int?>("MechanicRating")
                        .HasColumnType("INTEGER");

                    b.Property<int>("Rating")
                        .HasColumnType("INTEGER");

                    b.Property<Guid>("RepairJobId")
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.HasIndex("RepairJobId")
                        .IsUnique();

                    b.ToTable("Reviews");
                });

            modelBuilder.Entity("AutoNex.Api.Models.User", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("TEXT");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("TEXT");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.Property<string>("Role")
                        .IsRequired()
                        .HasColumnType("TEXT");

                    b.HasKey("Id");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.ToTable("Users");
                });

            modelBuilder.Entity("AutoNex.Api.Models.RepairHistory", b =>
                {
                    b.HasOne("AutoNex.Api.Models.RepairJob", "RepairJob")
                        .WithMany("History")
                        .HasForeignKey("RepairJobId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("RepairJob");
                });

            modelBuilder.Entity("AutoNex.Api.Models.RepairJob", b =>
                {
                    b.HasOne("AutoNex.Api.Models.User", "Customer")
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("AutoNex.Api.Models.Mechanic", "Mechanic")
                        .WithMany("RepairJobs")
                        .HasForeignKey("MechanicId")
                        .OnDelete(DeleteBehavior.SetNull);

                    b.Navigation("Customer");

                    b.Navigation("Mechanic");
                });

            modelBuilder.Entity("AutoNex.Api.Models.Review", b =>
                {
                    b.HasOne("AutoNex.Api.Models.RepairJob", "RepairJob")
                        .WithOne("Review")
                        .HasForeignKey("AutoNex.Api.Models.Review", "RepairJobId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("RepairJob");
                });

            modelBuilder.Entity("AutoNex.Api.Models.Mechanic", b =>
                {
                    b.Navigation("RepairJobs");
                });

            modelBuilder.Entity("AutoNex.Api.Models.RepairJob", b =>
                {
                    b.Navigation("History");

                    b.Navigation("Review");
                });
#pragma warning restore 612, 618
        }
    }
}
